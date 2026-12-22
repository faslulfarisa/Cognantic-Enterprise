using System.Security.Claims;
using Cognantic.Application.Common.Interfaces;
using Cognantic.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Cognantic.Application.Features.Admin.Branches;

public enum UpdateBranchStatus
{
    Updated,
    Denied,
    Invalid,
    Conflict
}

public record UpdateBranchResult(
    UpdateBranchStatus Status,
    BranchResponse? Branch = null);

public record UpdateBranchCommand(
    ClaimsPrincipal Principal,
    Guid OrganizationId,
    Guid BranchId,
    string Name,
    byte[] RowVersion,
    string CorrelationId)
    : IRequest<UpdateBranchResult>;

public class UpdateBranchHandler
    : IRequestHandler<UpdateBranchCommand, UpdateBranchResult>
{
    private readonly ICognanticDbContext _context;
    private readonly IClinicAdministrationScope _scope;

    public UpdateBranchHandler(
        ICognanticDbContext context,
        IClinicAdministrationScope scope)
    {
        _context = context;
        _scope = scope;
    }

    public async Task<UpdateBranchResult> Handle(
        UpdateBranchCommand request,
        CancellationToken cancellationToken)
    {
        if (request.Principal.Identity?.IsAuthenticated != true ||
            !Guid.TryParse(
                request.Principal.FindFirst(
                    ClaimTypes.NameIdentifier)?.Value,
                out var actorId))
        {
            return new UpdateBranchResult(
                UpdateBranchStatus.Denied);
        }

        var name = request.Name?.Trim();

        if (string.IsNullOrWhiteSpace(name) ||
            name.Length > 150 ||
            request.RowVersion?.Length != 8)
        {
            return new UpdateBranchResult(
                UpdateBranchStatus.Invalid);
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

        // Retrieve only an authorized branch
        var branch = await _scope
            .GetManageableBranches(request.Principal)
            .AsTracking()
            .SingleOrDefaultAsync(
                b => b.Id == request.BranchId &&
                     b.OrganizationId == request.OrganizationId,
                cancellationToken);

        if (branch == null)
        {
            AddAudit(AuditOutcome.Denied, null);

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new UpdateBranchResult(
                UpdateBranchStatus.Denied);
        }

        // Reject outdated versions
        if (!branch.RowVersion.SequenceEqual(request.RowVersion))
        {
            AddAudit(AuditOutcome.Failed, branch);

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new UpdateBranchResult(
                UpdateBranchStatus.Conflict);
        }

        branch.Name = name;

        await _context.SaveChangesAsync(cancellationToken);

        AddAudit(AuditOutcome.Succeeded, branch);

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new UpdateBranchResult(
            UpdateBranchStatus.Updated,
            new BranchResponse(
                branch.Id,
                branch.OrganizationId,
                branch.Name,
                branch.RowVersion));

        void AddAudit(AuditOutcome outcome, Branch? resource)
        {
            _context.SecurityAuditEvents.Add(
                new SecurityAuditEvent
                {
                    ActorIdentityUserId = actorId,
                    OrganizationId = resource?.OrganizationId,
                    BranchId = resource?.Id,
                    OccurredAtUtc = DateTimeOffset.UtcNow,
                    Action = "BranchUpdate",
                    ResourceType = "Branch",
                    ResourceId = request.BranchId,
                    ResourceVersion = resource?.RowVersion,
                    Outcome = outcome,
                    CorrelationId = correlationId
                });
        }
    }
}