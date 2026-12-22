using System.Security.Claims;
using Cognantic.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Cognantic.Application.Features.Admin.Branches;

public record BranchResponse(
    Guid Id,
    Guid OrganizationId,
    string Name,
    byte[] RowVersion);

public record BranchPage(
    IReadOnlyList<BranchResponse> Items,
    Guid? NextCursor);

// Retrieve branches within authorized organization scope
public record GetBranchesQuery(
    ClaimsPrincipal Principal,
    Guid OrganizationId,
    Guid? AfterId,
    int Limit) : IRequest<BranchPage?>;

public class GetBranchesHandler
    : IRequestHandler<GetBranchesQuery, BranchPage?>
{
    private readonly IClinicAdministrationScope _scope;

    public GetBranchesHandler(
        IClinicAdministrationScope scope)
    {
        _scope = scope;
    }

    public async Task<BranchPage?> Handle(
        GetBranchesQuery request,
        CancellationToken cancellationToken)
    {
        var query = _scope
            .GetManageableBranches(request.Principal)
            .Where(b =>
                b.OrganizationId == request.OrganizationId);

        var canManageOrganization =
            await _scope.CanManageOrganizationAsync(
                request.Principal,
                request.OrganizationId,
                cancellationToken);

        if (!canManageOrganization &&
            !await query.AnyAsync(cancellationToken))
        {
            return null;
        }

        if (request.AfterId is Guid afterId)
        {
            query = query.Where(
                b => b.Id.CompareTo(afterId) > 0);
        }

        var limit = Math.Clamp(request.Limit, 1, 100);

        var items = await query
            .OrderBy(b => b.Id)
            .Take(limit + 1)
            .Select(b => new BranchResponse(
                b.Id,
                b.OrganizationId,
                b.Name,
                b.RowVersion))
            .ToListAsync(cancellationToken);

        Guid? nextCursor = null;

        if (items.Count > limit)
        {
            nextCursor = items[limit - 1].Id;
            items.RemoveAt(limit);
        }

        return new BranchPage(items, nextCursor);
    }
}

// Retrieve one authorized branch
public record GetBranchQuery(
    ClaimsPrincipal Principal,
    Guid OrganizationId,
    Guid BranchId) : IRequest<BranchResponse?>;

public class GetBranchHandler
    : IRequestHandler<GetBranchQuery, BranchResponse?>
{
    private readonly IClinicAdministrationScope _scope;

    public GetBranchHandler(
        IClinicAdministrationScope scope)
    {
        _scope = scope;
    }

    public async Task<BranchResponse?> Handle(
        GetBranchQuery request,
        CancellationToken cancellationToken)
    {
        return await _scope
            .GetManageableBranches(request.Principal)
            .Where(b =>
                b.OrganizationId == request.OrganizationId &&
                b.Id == request.BranchId)
            .Select(b => new BranchResponse(
                b.Id,
                b.OrganizationId,
                b.Name,
                b.RowVersion))
            .SingleOrDefaultAsync(cancellationToken);
    }
}