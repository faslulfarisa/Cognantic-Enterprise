using System.Security.Claims;
using Cognantic.Application.Common.Interfaces;
using Cognantic.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Cognantic.Application.Features.Admin.Departments;

public enum SaveDepartmentStatus
{
    Saved,
    Denied,
    Invalid,
    Conflict
}

public record SaveDepartmentResult(
    SaveDepartmentStatus Status,
    DepartmentResponse? Department = null);

public record SaveDepartmentCommand(
    ClaimsPrincipal Principal,
    Guid OrganizationId,
    Guid BranchId,
    Guid? DepartmentId,
    string Name,
    byte[]? RowVersion,
    string CorrelationId)
    : IRequest<SaveDepartmentResult>;

public class SaveDepartmentHandler
    : IRequestHandler<SaveDepartmentCommand,
        SaveDepartmentResult>
{
    private readonly ICognanticDbContext _context;
    private readonly IClinicAdministrationScope _scope;

    public SaveDepartmentHandler(
        ICognanticDbContext context,
        IClinicAdministrationScope scope)
    {
        _context = context;
        _scope = scope;
    }

    public async Task<SaveDepartmentResult> Handle(
        SaveDepartmentCommand request,
        CancellationToken cancellationToken)
    {
        if (request.Principal.Identity?.IsAuthenticated != true ||
            !Guid.TryParse(
                request.Principal.FindFirst(
                    ClaimTypes.NameIdentifier)?.Value,
                out var actorId))
        {
            return new SaveDepartmentResult(
                SaveDepartmentStatus.Denied);
        }

        var name = request.Name?.Trim();
        var isUpdate = request.DepartmentId.HasValue;

        if (string.IsNullOrWhiteSpace(name) ||
            name.Length > 150 ||
            (isUpdate
                ? request.RowVersion?.Length != 8
                : request.RowVersion != null))
        {
            return new SaveDepartmentResult(
                SaveDepartmentStatus.Invalid);
        }

        var correlationId =
            string.IsNullOrWhiteSpace(request.CorrelationId)
                ? Guid.NewGuid().ToString("N")
                : request.CorrelationId;

        if (correlationId.Length > 128)
            correlationId = correlationId[..128];

        await using var transaction =
            await _context.BeginSerializableTransactionAsync(
                cancellationToken);

        var authorized = await _scope.CanManageBranchAsync(
            request.Principal,
            request.OrganizationId,
            request.BranchId,
            cancellationToken);

        if (!authorized)
        {
            AddAudit(AuditOutcome.Denied, null, false);

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new SaveDepartmentResult(
                SaveDepartmentStatus.Denied);
        }

        Department department;

        if (isUpdate)
        {
            var existing = await _context.Departments
                .SingleOrDefaultAsync(
                    d => d.Id == request.DepartmentId &&
                         d.OrganizationId == request.OrganizationId &&
                         d.BranchId == request.BranchId &&
                         d.IsActive,
                    cancellationToken);

            if (existing == null)
            {
                AddAudit(AuditOutcome.Denied, null, true);

                await _context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                return new SaveDepartmentResult(
                    SaveDepartmentStatus.Denied);
            }

            if (!existing.RowVersion.SequenceEqual(
                    request.RowVersion!))
            {
                AddAudit(AuditOutcome.Failed, existing, true);

                await _context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                return new SaveDepartmentResult(
                    SaveDepartmentStatus.Conflict);
            }

            department = existing;
            department.Name = name;
        }
        else
        {
            department = new Department
            {
                Id = Guid.NewGuid(),
                OrganizationId = request.OrganizationId,
                BranchId = request.BranchId,
                Name = name,
                IsActive = true,
                CreatedTime = DateTime.UtcNow,
                CreatedBy = actorId.ToString()
            };

            _context.Departments.Add(department);
        }

        await _context.SaveChangesAsync(cancellationToken);

        AddAudit(AuditOutcome.Succeeded, department, true);

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new SaveDepartmentResult(
            SaveDepartmentStatus.Saved,
            new DepartmentResponse(
                department.Id,
                department.OrganizationId,
                department.BranchId,
                department.Name,
                department.RowVersion));

        void AddAudit(
            AuditOutcome outcome,
            Department? resource,
            bool scopeVerified)
        {
            _context.SecurityAuditEvents.Add(
                new SecurityAuditEvent
                {
                    ActorIdentityUserId = actorId,

                    OrganizationId = scopeVerified
                        ? request.OrganizationId : null,

                    BranchId = scopeVerified
                        ? request.BranchId : null,

                    OccurredAtUtc = DateTimeOffset.UtcNow,
                    Action = isUpdate
                        ? "DepartmentUpdate"
                        : "DepartmentCreate",

                    ResourceType = "Department",
                    ResourceId = resource?.Id
                        ?? request.DepartmentId,

                    ResourceVersion = resource?.RowVersion,
                    Outcome = outcome,
                    CorrelationId = correlationId
                });
        }
    }
}