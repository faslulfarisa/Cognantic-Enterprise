using System.Security.Claims;
using Cognantic.Application.Common.Interfaces;
using Cognantic.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Cognantic.Application.Features.Admin.ClinicianAssignments;

public enum SaveClinicianAssignmentStatus
{
    Saved,
    Denied,
    Invalid,
    Conflict
}

public record SaveClinicianAssignmentResult(
    SaveClinicianAssignmentStatus Status,
    ClinicianAssignmentResponse? Assignment = null);

public record SaveClinicianAssignmentCommand(
    ClaimsPrincipal Principal,
    Guid OrganizationId,
    Guid BranchId,
    Guid? AssignmentId,
    Guid? ClinicianProfileId,
    byte[]? RowVersion,
    string CorrelationId)
    : IRequest<SaveClinicianAssignmentResult>;

public class SaveClinicianAssignmentHandler
    : IRequestHandler<SaveClinicianAssignmentCommand,
        SaveClinicianAssignmentResult>
{
    private readonly ICognanticDbContext _context;
    private readonly IClinicAdministrationScope _scope;

    public SaveClinicianAssignmentHandler(
        ICognanticDbContext context,
        IClinicAdministrationScope scope)
    {
        _context = context;
        _scope = scope;
    }

    public async Task<SaveClinicianAssignmentResult> Handle(
        SaveClinicianAssignmentCommand request,
        CancellationToken cancellationToken)
    {
        if (request.Principal.Identity?.IsAuthenticated != true ||
            !Guid.TryParse(
                request.Principal.FindFirst(
                    ClaimTypes.NameIdentifier)?.Value,
                out var actorId))
        {
            return new(SaveClinicianAssignmentStatus.Denied);
        }

        bool isRetirement = request.AssignmentId.HasValue;

        if (isRetirement)
        {
            if (request.AssignmentId == Guid.Empty ||
                request.RowVersion is not { Length: 8 } ||
                request.ClinicianProfileId.HasValue)
            {
                return new(SaveClinicianAssignmentStatus.Invalid);
            }
        }
        else
        {
            if (!request.ClinicianProfileId.HasValue ||
                request.ClinicianProfileId == Guid.Empty ||
                request.RowVersion != null)
            {
                return new(SaveClinicianAssignmentStatus.Invalid);
            }
        }

        var action = isRetirement
            ? "ClinicianAssignmentRetire"
            : "ClinicianAssignmentCreate";

        var correlationId =
            string.IsNullOrWhiteSpace(request.CorrelationId)
                ? Guid.NewGuid().ToString("N")
                : request.CorrelationId;

        if (correlationId.Length > 128)
            correlationId = correlationId[..128];

        await using var transaction =
            await _context.BeginSerializableTransactionAsync(
                cancellationToken);

        // Reevaluate current branch permissions
        if (!await _scope.CanManageBranchAsync(
                request.Principal,
                request.OrganizationId,
                request.BranchId,
                cancellationToken))
        {
            AddAudit(AuditOutcome.Denied, null, false);

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new(SaveClinicianAssignmentStatus.Denied);
        }

        ClinicianAssignment assignment;

        var now = DateTimeOffset.UtcNow;

        if (isRetirement)
        {
            var existingAssignment =
                await _context.ClinicianAssignments
                    .AsTracking()
                    .SingleOrDefaultAsync(
                        a => a.Id == request.AssignmentId &&
                             a.OrganizationId == request.OrganizationId &&
                             a.BranchId == request.BranchId,
                        cancellationToken);

            if (existingAssignment == null)
            {
                AddAudit(AuditOutcome.Denied, null, true);

                await _context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                return new(SaveClinicianAssignmentStatus.Denied);
            }

            // Reject inactive assignments and stale versions
            if (!existingAssignment.IsActive ||
                !existingAssignment.RowVersion.SequenceEqual(
                    request.RowVersion!) ||
                now <= existingAssignment.EffectiveFromUtc)
            {
                AddAudit(
                    AuditOutcome.Failed,
                    existingAssignment,
                    true);

                await _context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                return new(SaveClinicianAssignmentStatus.Conflict);
            }

            // Retire the assignment without deleting its history
            assignment = existingAssignment;

            assignment.IsActive = false;

            if (!assignment.EffectiveToUtc.HasValue ||
                assignment.EffectiveToUtc.Value > now)
            {
                assignment.EffectiveToUtc = now;
            }
        }
        else
        {
            // Validate clinician ownership
            var clinicianExists =
                await _context.ClinicianProfiles.AnyAsync(
                    c => c.Id == request.ClinicianProfileId &&
                         c.OrganizationId == request.OrganizationId &&
                         c.IsActive,
                    cancellationToken);

            if (!clinicianExists)
            {
                AddAudit(AuditOutcome.Denied, null, true);

                await _context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                return new(SaveClinicianAssignmentStatus.Denied);
            }

            // Prevent duplicate active assignments
            var alreadyAssigned =
                await _context.ClinicianAssignments.AnyAsync(
                    a => a.OrganizationId == request.OrganizationId &&
                         a.BranchId == request.BranchId &&
                         a.ClinicianProfileId ==
                             request.ClinicianProfileId &&
                         a.IsActive,
                    cancellationToken);

            if (alreadyAssigned)
            {
                AddAudit(AuditOutcome.Failed, null, true);

                await _context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                return new(SaveClinicianAssignmentStatus.Conflict);
            }

            assignment = new ClinicianAssignment
            {
                Id = Guid.NewGuid(),
                OrganizationId = request.OrganizationId,
                BranchId = request.BranchId,
                ClinicianProfileId =
                    request.ClinicianProfileId!.Value,
                EffectiveFromUtc = now,
                EffectiveToUtc = null,
                IsActive = true,
                CreatedTime = DateTime.UtcNow,
                CreatedBy = actorId.ToString()
            };

            _context.ClinicianAssignments.Add(assignment);
        }

        await _context.SaveChangesAsync(cancellationToken);

        // Persist audit evidence within the same transaction
        AddAudit(AuditOutcome.Succeeded, assignment, true);

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new(
            SaveClinicianAssignmentStatus.Saved,
            new ClinicianAssignmentResponse(
                assignment.Id,
                assignment.OrganizationId,
                assignment.BranchId,
                assignment.ClinicianProfileId,
                assignment.EffectiveFromUtc,
                assignment.EffectiveToUtc,
                assignment.IsActive,
                assignment.RowVersion));

        void AddAudit(
            AuditOutcome outcome,
            ClinicianAssignment? resource,
            bool scopeVerified)
        {
            _context.SecurityAuditEvents.Add(
                new SecurityAuditEvent
                {
                    OccurredAtUtc = DateTimeOffset.UtcNow,
                    ActorIdentityUserId = actorId,
                    OrganizationId = scopeVerified
                        ? request.OrganizationId
                        : null,
                    BranchId = scopeVerified
                        ? request.BranchId
                        : null,
                    Action = action,
                    ResourceType = "ClinicianAssignment",
                    ResourceId =
                        resource?.Id ?? request.AssignmentId,
                    ResourceVersion = resource?.RowVersion,
                    Outcome = outcome,
                    CorrelationId = correlationId
                });
        }
    }
}