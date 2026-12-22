using System.Security.Claims;
using Cognantic.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Cognantic.Application.Features.Admin.Departments;

public record DepartmentResponse(
    Guid Id,
    Guid OrganizationId,
    Guid BranchId,
    string Name,
    byte[] RowVersion);

public record DepartmentPage(
    IReadOnlyList<DepartmentResponse> Items,
    Guid? NextCursor);

public record GetDepartmentsQuery(
    ClaimsPrincipal Principal,
    Guid OrganizationId,
    Guid BranchId,
    Guid? AfterId,
    int Limit) : IRequest<DepartmentPage?>;

public record GetDepartmentQuery(
    ClaimsPrincipal Principal,
    Guid OrganizationId,
    Guid BranchId,
    Guid DepartmentId) : IRequest<DepartmentResponse?>;

public class DepartmentQueryHandler
    : IRequestHandler<GetDepartmentsQuery, DepartmentPage?>,
      IRequestHandler<GetDepartmentQuery, DepartmentResponse?>
{
    private readonly ICognanticDbContext _context;
    private readonly IClinicAdministrationScope _scope;

    public DepartmentQueryHandler(
        ICognanticDbContext context,
        IClinicAdministrationScope scope)
    {
        _context = context;
        _scope = scope;
    }

    public async Task<DepartmentPage?> Handle(
        GetDepartmentsQuery request,
        CancellationToken cancellationToken)
    {
        var authorized = await _scope.CanManageBranchAsync(
            request.Principal,
            request.OrganizationId,
            request.BranchId,
            cancellationToken);

        if (!authorized)
            return null;

        var branches = _scope.GetManageableBranches(
            request.Principal);

        var query = _context.Departments
            .AsNoTracking()
            .Where(d =>
                d.IsActive &&
                d.OrganizationId == request.OrganizationId &&
                d.BranchId == request.BranchId &&
                branches.Any(b =>
                    b.Id == d.BranchId &&
                    b.OrganizationId == d.OrganizationId));

        if (request.AfterId is Guid afterId)
        {
            query = query.Where(
                d => d.Id.CompareTo(afterId) > 0);
        }

        var limit = Math.Clamp(request.Limit, 1, 100);

        var items = await query
            .OrderBy(d => d.Id)
            .Take(limit + 1)
            .Select(d => new DepartmentResponse(
                d.Id,
                d.OrganizationId,
                d.BranchId,
                d.Name,
                d.RowVersion))
            .ToListAsync(cancellationToken);

        Guid? nextCursor = null;

        if (items.Count > limit)
        {
            nextCursor = items[limit - 1].Id;
            items.RemoveAt(limit);
        }

        return new DepartmentPage(items, nextCursor);
    }

    public async Task<DepartmentResponse?> Handle(
        GetDepartmentQuery request,
        CancellationToken cancellationToken)
    {
        var branches = _scope.GetManageableBranches(
            request.Principal);

        return await _context.Departments
            .AsNoTracking()
            .Where(d =>
                d.IsActive &&
                d.Id == request.DepartmentId &&
                d.OrganizationId == request.OrganizationId &&
                d.BranchId == request.BranchId &&
                branches.Any(b =>
                    b.Id == d.BranchId &&
                    b.OrganizationId == d.OrganizationId))
            .Select(d => new DepartmentResponse(
                d.Id,
                d.OrganizationId,
                d.BranchId,
                d.Name,
                d.RowVersion))
            .SingleOrDefaultAsync(cancellationToken);
    }
}