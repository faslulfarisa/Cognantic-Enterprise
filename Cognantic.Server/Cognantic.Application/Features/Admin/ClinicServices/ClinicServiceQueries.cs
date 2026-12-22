using System.Security.Claims;
using Cognantic.Application.Common.Interfaces;
using Cognantic.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Cognantic.Application.Features.Admin.ClinicServices;

public record ClinicServiceResponse(
    Guid Id,
    Guid OrganizationId,
    Guid BranchId,
    Guid? DepartmentId,
    string Name,
    bool IsPublished,
    byte[] RowVersion);

public record ClinicServicePage(
    IReadOnlyList<ClinicServiceResponse> Items,
    Guid? NextCursor);

public record GetClinicServicesQuery(
    ClaimsPrincipal Principal,
    Guid OrganizationId,
    Guid BranchId,
    Guid? AfterId,
    int Limit)
    : IRequest<ClinicServicePage?>;

public record GetClinicServiceQuery(
    ClaimsPrincipal Principal,
    Guid OrganizationId,
    Guid BranchId,
    Guid ServiceId)
    : IRequest<ClinicServiceResponse?>;

public class ClinicServiceQueriesHandler :
    IRequestHandler<GetClinicServicesQuery, ClinicServicePage?>,
    IRequestHandler<GetClinicServiceQuery, ClinicServiceResponse?>
{
    private readonly ICognanticDbContext _context;
    private readonly IClinicAdministrationScope _scope;

    public ClinicServiceQueriesHandler(
        ICognanticDbContext context,
        IClinicAdministrationScope scope)
    {
        _context = context;
        _scope = scope;
    }

    // Restrict clinic services to authorized branches
    private IQueryable<ClinicService> GetScopedServices(
        ClaimsPrincipal principal,
        Guid organizationId,
        Guid branchId)
    {
        var branches = _scope.GetManageableBranches(principal);

        return _context.ClinicServices
            .AsNoTracking()
            .Where(s =>
                s.IsActive &&
                s.OrganizationId == organizationId &&
                s.BranchId == branchId &&
                branches.Any(b =>
                    b.OrganizationId == s.OrganizationId &&
                    b.Id == s.BranchId));
    }

    // List authorized clinic services
    public async Task<ClinicServicePage?> Handle(
        GetClinicServicesQuery request,
        CancellationToken cancellationToken)
    {
        if (!await _scope.CanManageBranchAsync(
                request.Principal,
                request.OrganizationId,
                request.BranchId,
                cancellationToken))
        {
            return null;
        }

        var limit = Math.Clamp(request.Limit, 1, 100);

        var query = GetScopedServices(
            request.Principal,
            request.OrganizationId,
            request.BranchId);

        if (request.AfterId.HasValue)
        {
            query = query.Where(s =>
                s.Id.CompareTo(request.AfterId.Value) > 0);
        }

        var items = await query
            .OrderBy(s => s.Id)
            .Take(limit + 1)
            .Select(s => new ClinicServiceResponse(
                s.Id,
                s.OrganizationId,
                s.BranchId,
                s.DepartmentId,
                s.Name,
                s.IsPublished,
                s.RowVersion))
            .ToListAsync(cancellationToken);

        var hasMore = items.Count > limit;

        if (hasMore)
            items.RemoveAt(items.Count - 1);

        return new ClinicServicePage(
            items,
            hasMore ? items[^1].Id : null);
    }

    // Retrieve an individual authorized clinic service
    public async Task<ClinicServiceResponse?> Handle(
        GetClinicServiceQuery request,
        CancellationToken cancellationToken)
    {
        return await GetScopedServices(
                request.Principal,
                request.OrganizationId,
                request.BranchId)
            .Where(s => s.Id == request.ServiceId)
            .Select(s => new ClinicServiceResponse(
                s.Id,
                s.OrganizationId,
                s.BranchId,
                s.DepartmentId,
                s.Name,
                s.IsPublished,
                s.RowVersion))
            .SingleOrDefaultAsync(cancellationToken);
    }
}