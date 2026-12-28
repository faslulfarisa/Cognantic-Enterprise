using System.Security.Claims;
using Cognantic.Application.Common.Interfaces;
using Cognantic.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Cognantic.Application.Features.Patients;

public record PatientPortalResponse(
    Guid Id,
    Guid OrganizationId,
    string OrganizationName);

public record PatientPortalPage(
    IReadOnlyList<PatientPortalResponse> Items,
    Guid? NextCursor);

public record GetPatientPortalQuery(
    ClaimsPrincipal Principal,
    Guid? AfterId,
    int Limit)
    : IRequest<PatientPortalPage?>;

public record GetPatientPortalIdentityQuery(
    ClaimsPrincipal Principal,
    Guid OrganizationId,
    Guid PatientIdentityId)
    : IRequest<PatientPortalResponse?>;

public class PatientPortalQueriesHandler :
    IRequestHandler<GetPatientPortalQuery, PatientPortalPage?>,
    IRequestHandler<GetPatientPortalIdentityQuery,
        PatientPortalResponse?>
{
    private sealed class OwnedPatientIdentity
{
    public Guid Id { get; init; }
    public Guid OrganizationId { get; init; }
    public string OrganizationName { get; init; } = string.Empty;
}
    private readonly ICognanticDbContext _context;

    public PatientPortalQueriesHandler(
        ICognanticDbContext context)
    {
        _context = context;
    }

    // Resolve patient ownership from the authenticated identity
   private IQueryable<OwnedPatientIdentity> GetOwnedIdentities(
    ClaimsPrincipal principal)
    {
        var identities = _context.ClinicPatientIdentities
            .AsNoTracking();

        if (principal.Identity?.IsAuthenticated != true ||
            !Guid.TryParse(
                principal.FindFirst(
                    ClaimTypes.NameIdentifier)?.Value,
                out var identityUserId))
        {
            identities = identities.Where(p => false);
        }
        else
        {
            identities = identities.Where(p =>
                p.IdentityUserId == identityUserId &&
                p.IsActive &&
                (
                    p.LegacyPatientId == null ||
                    _context.LegacyIdentityMappings.Any(m =>
                        m.IdentityUserId == identityUserId &&
                        m.LegacyPatientId == p.LegacyPatientId &&
                        m.Status == LegacyIdentityStatus.Verified &&
                        m.VerifiedAtUtc != null &&
                        m.IsActive)
                ));
        }

        return from patient in identities
               join organization in _context.Organizations
                   on patient.OrganizationId equals organization.Id
               where organization.IsActive
            select new OwnedPatientIdentity
{
    Id = patient.Id,
    OrganizationId = organization.Id,
    OrganizationName = organization.Name
};
    }

    // List the patient's own authorized identities
    public async Task<PatientPortalPage?> Handle(
        GetPatientPortalQuery request,
        CancellationToken cancellationToken)
    {
        var query = GetOwnedIdentities(request.Principal);

        if (!await query.AnyAsync(cancellationToken))
            return null;

        var limit = Math.Clamp(request.Limit, 1, 100);

        if (request.AfterId.HasValue)
        {
            query = query.Where(p =>
                p.Id.CompareTo(request.AfterId.Value) > 0);
        }

       var items = await query
    .OrderBy(p => p.Id)
    .Take(limit + 1)
    .Select(p => new PatientPortalResponse(
        p.Id,
        p.OrganizationId,
        p.OrganizationName))
    .ToListAsync(cancellationToken);

        var hasMore = items.Count > limit;

        if (hasMore)
            items.RemoveAt(items.Count - 1);

        return new PatientPortalPage(
            items,
            hasMore ? items[^1].Id : null);
    }

    // Retrieve only an identity owned by the current patient
    public async Task<PatientPortalResponse?> Handle(
        GetPatientPortalIdentityQuery request,
        CancellationToken cancellationToken)
    {
      return await GetOwnedIdentities(request.Principal)
    .Where(p =>
        p.OrganizationId == request.OrganizationId &&
        p.Id == request.PatientIdentityId)
    .Select(p => new PatientPortalResponse(
        p.Id,
        p.OrganizationId,
        p.OrganizationName))
    .SingleOrDefaultAsync(cancellationToken);
    }
}