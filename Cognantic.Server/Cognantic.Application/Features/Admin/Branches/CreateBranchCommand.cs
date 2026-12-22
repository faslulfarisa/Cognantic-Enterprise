using System.Security.Claims;
using Cognantic.Application.Common.Interfaces;
using Cognantic.Domain.Entities;
using MediatR;

namespace Cognantic.Application.Features.Admin.Branches;

public enum CreateBranchStatus
{
    Created,
    Denied,
    Invalid
}

public record CreateBranchResult(
    CreateBranchStatus Status,
    BranchResponse? Branch = null);

public record CreateBranchCommand(
    ClaimsPrincipal Principal,
    Guid OrganizationId,
    string Name,
    string CorrelationId)
    : IRequest<CreateBranchResult>;

public class CreateBranchHandler
    : IRequestHandler<CreateBranchCommand, CreateBranchResult>
{
    private readonly ICognanticDbContext _context;
    private readonly IClinicAdministrationScope _scope;

    public CreateBranchHandler(
        ICognanticDbContext context,
        IClinicAdministrationScope scope)
    {
        _context = context;
        _scope = scope;
    }

    public async Task<CreateBranchResult> Handle(
        CreateBranchCommand request,
        CancellationToken cancellationToken)
    {
        if (request.Principal.Identity?.IsAuthenticated != true ||
            !Guid.TryParse(
                request.Principal.FindFirst(
                    ClaimTypes.NameIdentifier)?.Value,
                out var actorId))
        {
            return new CreateBranchResult(
                CreateBranchStatus.Denied);
        }

        var name = request.Name?.Trim();

        if (string.IsNullOrWhiteSpace(name) ||
            name.Length > 150)
        {
            return new CreateBranchResult(
                CreateBranchStatus.Invalid);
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

        // Reevaluate current organization permission
        var authorized =
            await _scope.CanManageOrganizationAsync(
                request.Principal,
                request.OrganizationId,
                cancellationToken);

        if (!authorized)
        {
            _context.SecurityAuditEvents.Add(
                new SecurityAuditEvent
                {
                    ActorIdentityUserId = actorId,
                    OccurredAtUtc = DateTimeOffset.UtcNow,
                    Action = "BranchCreate",
                    ResourceType = "Organization",
                    ResourceId = request.OrganizationId,
                    Outcome = AuditOutcome.Denied,
                    CorrelationId = correlationId
                });

            await _context.SaveChangesAsync(
                cancellationToken);

            await transaction.CommitAsync(
                cancellationToken);

            return new CreateBranchResult(
                CreateBranchStatus.Denied);
        }

        var branch = new Branch
        {
            Id = Guid.NewGuid(),
            OrganizationId = request.OrganizationId,
            Name = name,
            IsActive = true,
            CreatedTime = DateTime.UtcNow,
            CreatedBy = actorId.ToString()
        };

        _context.Branches.Add(branch);

        // Obtain the generated database row version
        await _context.SaveChangesAsync(
            cancellationToken);

        _context.SecurityAuditEvents.Add(
            new SecurityAuditEvent
            {
                ActorIdentityUserId = actorId,
                OrganizationId = branch.OrganizationId,
                BranchId = branch.Id,
                OccurredAtUtc = DateTimeOffset.UtcNow,
                Action = "BranchCreate",
                ResourceType = "Branch",
                ResourceId = branch.Id,
                ResourceVersion = branch.RowVersion,
                Outcome = AuditOutcome.Succeeded,
                CorrelationId = correlationId
            });

        await _context.SaveChangesAsync(
            cancellationToken);

        await transaction.CommitAsync(
            cancellationToken);

        return new CreateBranchResult(
            CreateBranchStatus.Created,
            new BranchResponse(
                branch.Id,
                branch.OrganizationId,
                branch.Name,
                branch.RowVersion));
    }
}
