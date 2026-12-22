using System.Security.Claims;
using Cognantic.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Cognantic.Application.Features.Admin.Organizations;

public record OrganizationResponse(
    Guid Id,
    string Name,
    byte[] RowVersion);

public record OrganizationPage(
    IReadOnlyList<OrganizationResponse> Items,
    Guid? NextCursor);

// Retrieve authorized organizations
public record GetOrganizationsQuery(
    ClaimsPrincipal Principal,
    Guid? AfterId,
    int Limit) : IRequest<OrganizationPage?>;

public class GetOrganizationsHandler
    : IRequestHandler<GetOrganizationsQuery, OrganizationPage?>
{
    private readonly IClinicAdministrationScope _scope;

    public GetOrganizationsHandler(
        IClinicAdministrationScope scope)
    {
        _scope = scope;
    }

    public async Task<OrganizationPage?> Handle(
        GetOrganizationsQuery request,
        CancellationToken cancellationToken)
    {
        var query = _scope.GetManageableOrganizations(
            request.Principal);

        if (!await query.AnyAsync(cancellationToken))
            return null;

        if (request.AfterId is Guid afterId)
        {
            query = query.Where(
                o => o.Id.CompareTo(afterId) > 0);
        }

        var limit = Math.Clamp(request.Limit, 1, 100);

        var items = await query
            .OrderBy(o => o.Id)
            .Take(limit + 1)
            .Select(o => new OrganizationResponse(
                o.Id,
                o.Name,
                o.RowVersion))
            .ToListAsync(cancellationToken);

        Guid? nextCursor = null;

        if (items.Count > limit)
        {
            nextCursor = items[limit - 1].Id;
            items.RemoveAt(limit);
        }

        return new OrganizationPage(items, nextCursor);
    }
}

// Retrieve a single authorized organization
public record GetOrganizationQuery(
    ClaimsPrincipal Principal,
    Guid OrganizationId) : IRequest<OrganizationResponse?>;

public class GetOrganizationHandler
    : IRequestHandler<GetOrganizationQuery, OrganizationResponse?>
{
    private readonly IClinicAdministrationScope _scope;

    public GetOrganizationHandler(
        IClinicAdministrationScope scope)
    {
        _scope = scope;
    }

    public async Task<OrganizationResponse?> Handle(
        GetOrganizationQuery request,
        CancellationToken cancellationToken)
    {
        return await _scope
            .GetManageableOrganizations(request.Principal)
            .Where(o => o.Id == request.OrganizationId)
            .Select(o => new OrganizationResponse(
                o.Id,
                o.Name,
                o.RowVersion))
            .SingleOrDefaultAsync(cancellationToken);
    }
}