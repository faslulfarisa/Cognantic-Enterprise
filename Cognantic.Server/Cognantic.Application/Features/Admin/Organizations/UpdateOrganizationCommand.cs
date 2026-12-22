using System.Security.Claims;
using Cognantic.Application.Common.Interfaces;
using Cognantic.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Cognantic.Application.Features.Admin.Organizations;

public enum UpdateOrganizationStatus
{
    Updated,
    Denied,
    Invalid,
    Conflict
}

public record UpdateOrganizationResult(
    UpdateOrganizationStatus Status,
    OrganizationResponse? Organization = null);

public record UpdateOrganizationCommand(
    ClaimsPrincipal Principal,
    Guid OrganizationId,
    string Name,
    byte[] RowVersion,
    string CorrelationId)
    : IRequest<UpdateOrganizationResult>;

public class UpdateOrganizationHandler
    : IRequestHandler<UpdateOrganizationCommand,
        UpdateOrganizationResult>
{
    private readonly ICognanticDbContext _context;
    private readonly IClinicAdministrationScope _scope;

    public UpdateOrganizationHandler(
        ICognanticDbContext context,
        IClinicAdministrationScope scope)
    {
        _context = context;
        _scope = scope;
    }

    public async Task<UpdateOrganizationResult> Handle(
        UpdateOrganizationCommand request,
        CancellationToken cancellationToken)
    {
        if (request.Principal.Identity?.IsAuthenticated != true ||
            !Guid.TryParse(
                request.Principal.FindFirst(
                    ClaimTypes.NameIdentifier)?.Value,
                out var actorId))
        {
            return new UpdateOrganizationResult(
                UpdateOrganizationStatus.Denied);
        }

        var name = request.Name?.Trim();

        if (string.IsNullOrWhiteSpace(name) ||
            name.Length > 150 ||
            request.RowVersion?.Length != 8)
        {
            return new UpdateOrganizationResult(
                UpdateOrganizationStatus.Invalid);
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

        var organization = await _scope
            .GetManageableOrganizations(request.Principal)
            .AsTracking()
            .SingleOrDefaultAsync(
                o => o.Id == request.OrganizationId,
                cancellationToken);

        if (organization == null)
        {
            AddAudit(AuditOutcome.Denied, null);

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new UpdateOrganizationResult(
                UpdateOrganizationStatus.Denied);
        }

        if (!organization.RowVersion.SequenceEqual(
                request.RowVersion))
        {
            AddAudit(AuditOutcome.Failed, organization);

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new UpdateOrganizationResult(
                UpdateOrganizationStatus.Conflict);
        }

        organization.Name = name;

        await _context.SaveChangesAsync(cancellationToken);

        AddAudit(AuditOutcome.Succeeded, organization);

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new UpdateOrganizationResult(
            UpdateOrganizationStatus.Updated,
            new OrganizationResponse(
                organization.Id,
                organization.Name,
                organization.RowVersion));

        void AddAudit(
            AuditOutcome outcome,
            Organization? resource)
        {
            _context.SecurityAuditEvents.Add(
                new SecurityAuditEvent
                {
                    ActorIdentityUserId = actorId,
                    OrganizationId = resource?.Id,
                    OccurredAtUtc = DateTimeOffset.UtcNow,
                    Action = "OrganizationUpdate",
                    ResourceType = "Organization",
                    ResourceId = request.OrganizationId,
                    ResourceVersion = resource?.RowVersion,
                    Outcome = outcome,
                    CorrelationId = correlationId
                });
        }
    }
}