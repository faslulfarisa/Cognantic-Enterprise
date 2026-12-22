using System.Security.Claims;
using Cognantic.Application.Common.Interfaces;
using Cognantic.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Cognantic.Application.Features.Admin.ClinicianAssignments;

public record ClinicianAssignmentResponse(
    Guid Id,
    Guid OrganizationId,
    Guid BranchId,
    Guid ClinicianProfileId,
    DateTimeOffset EffectiveFromUtc,
    DateTimeOffset? EffectiveToUtc,
    bool IsActive,
    byte[] RowVersion);

public record ClinicianAssignmentPage(
    IReadOnlyList<ClinicianAssignmentResponse> Items,
    Guid? NextCursor);

public record GetClinicianAssignmentsQuery(
    ClaimsPrincipal Principal,
    Guid OrganizationId,
    Guid BranchId,
    Guid? AfterId,
    int Limit)
    : IRequest<ClinicianAssignmentPage?>;

public record GetClinicianAssignmentQuery(
    ClaimsPrincipal Principal,
    Guid OrganizationId,
    Guid BranchId,
    Guid AssignmentId)
    : IRequest<ClinicianAssignmentResponse?>;

public class ClinicianAssignmentQueriesHandler :
    IRequestHandler<GetClinicianAssignmentsQuery,
        ClinicianAssignmentPage?>,
    IRequestHandler<GetClinicianAssignmentQuery,
        ClinicianAssignmentResponse?>
{
    private readonly ICognanticDbContext _context;
    private readonly IClinicAdministrationScope _scope;

    public ClinicianAssignmentQueriesHandler(
        ICognanticDbContext context,
        IClinicAdministrationScope scope)
    {
        _context = context;
        _scope = scope;
    }

    // Restrict assignments to authorized branches
    private IQueryable<ClinicianAssignment> GetScopedAssignments(
        ClaimsPrincipal principal,
        Guid organizationId,
        Guid branchId)
    {
        var branches = _scope.GetManageableBranches(principal);

        return _context.ClinicianAssignments
            .AsNoTracking()
            .Where(a =>
                a.OrganizationId == organizationId &&
                a.BranchId == branchId &&
                branches.Any(b =>
                    b.OrganizationId == a.OrganizationId &&
                    b.Id == a.BranchId));
    }

    // List authorized clinician assignments
    public async Task<ClinicianAssignmentPage?> Handle(
        GetClinicianAssignmentsQuery request,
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

        var query = GetScopedAssignments(
            request.Principal,
            request.OrganizationId,
            request.BranchId);

        if (request.AfterId.HasValue)
        {
            query = query.Where(a =>
                a.Id.CompareTo(request.AfterId.Value) > 0);
        }

        var items = await query
            .OrderBy(a => a.Id)
            .Take(limit + 1)
            .Select(a => new ClinicianAssignmentResponse(
                a.Id,
                a.OrganizationId,
                a.BranchId,
                a.ClinicianProfileId,
                a.EffectiveFromUtc,
                a.EffectiveToUtc,
                a.IsActive,
                a.RowVersion))
            .ToListAsync(cancellationToken);

        var hasMore = items.Count > limit;

        if (hasMore)
            items.RemoveAt(items.Count - 1);

        return new ClinicianAssignmentPage(
            items,
            hasMore ? items[^1].Id : null);
    }

    // Retrieve an individual authorized assignment
    public async Task<ClinicianAssignmentResponse?> Handle(
        GetClinicianAssignmentQuery request,
        CancellationToken cancellationToken)
    {
        return await GetScopedAssignments(
                request.Principal,
                request.OrganizationId,
                request.BranchId)
            .Where(a => a.Id == request.AssignmentId)
            .Select(a => new ClinicianAssignmentResponse(
                a.Id,
                a.OrganizationId,
                a.BranchId,
                a.ClinicianProfileId,
                a.EffectiveFromUtc,
                a.EffectiveToUtc,
                a.IsActive,
                a.RowVersion))
            .SingleOrDefaultAsync(cancellationToken);
    }
}