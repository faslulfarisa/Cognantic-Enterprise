using System.Security.Claims;
using Cognantic.Domain.Entities;
using Cognantic.Infrastructure.Identity;
using Cognantic.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Cognantic.Application.Common.Interfaces;

namespace Cognantic.API.Security;

public class StaffGrantService : IClinicAdministrationScope{
    private readonly CognanticDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public StaffGrantService(
        CognanticDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // Resolve current staff grants from the database
    public IQueryable<StaffRoleGrant> GetCurrentGrants(
        ClaimsPrincipal principal)
    {
        var grants = _context.StaffRoleGrants.AsNoTracking();

        if (principal.Identity?.IsAuthenticated != true ||
            !Guid.TryParse(
                _userManager.GetUserId(principal),
                out var userId))
        {
            return grants.Where(g => false);
        }

        var now = DateTimeOffset.UtcNow;

        return grants.Where(g =>
            g.IdentityUserId == userId &&
            g.IsActive &&
            g.EffectiveFromUtc <= now &&
            (g.EffectiveToUtc == null ||
             g.EffectiveToUtc > now) &&

            _context.Users.Any(u =>
                u.Id == userId &&
                u.IsActive &&
                !u.RequiresEnrollment &&
                u.EmailConfirmed) &&

            _context.Organizations.Any(o =>
                o.Id == g.OrganizationId &&
                o.IsActive) &&

            (g.BranchId == null ||
             _context.Branches.Any(b =>
                 b.Id == g.BranchId &&
                 b.OrganizationId == g.OrganizationId &&
                 b.IsActive)));
    }

    // Restrict organization administration to scoped organization admins
    public IQueryable<Organization> GetManageableOrganizations(
        ClaimsPrincipal principal)
    {
        var grants = GetCurrentGrants(principal)
            .Where(g =>
                g.Role == StaffRole.OrganizationAdmin &&
                g.BranchId == null);

        return _context.Organizations
            .AsNoTracking()
            .Where(o =>
                o.IsActive &&
                grants.Any(g => g.OrganizationId == o.Id));
    }

    // Restrict branch administration to authorized scopes
    public IQueryable<Branch> GetManageableBranches(
        ClaimsPrincipal principal)
    {
        var grants = GetCurrentGrants(principal);

        return _context.Branches
            .AsNoTracking()
            .Where(b =>
                b.IsActive &&
                grants.Any(g =>
                    g.OrganizationId == b.OrganizationId &&
                    (
                        (g.Role == StaffRole.OrganizationAdmin &&
                         g.BranchId == null) ||

                        (g.Role == StaffRole.BranchAdmin &&
                         g.BranchId == b.Id)
                    )));
    }

    // Verify organization administration permission
    public Task<bool> CanManageOrganizationAsync(
        ClaimsPrincipal principal,
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        return GetManageableOrganizations(principal)
            .AnyAsync(
                o => o.Id == organizationId,
                cancellationToken);
    }

    // Verify branch administration permission
    public Task<bool> CanManageBranchAsync(
        ClaimsPrincipal principal,
        Guid organizationId,
        Guid branchId,
        CancellationToken cancellationToken = default)
    {
        return GetManageableBranches(principal)
            .AnyAsync(
                b => b.Id == branchId &&
                     b.OrganizationId == organizationId,
                cancellationToken);
    }
}