using System.Security.Claims;
using Cognantic.Domain.Entities;

namespace Cognantic.Application.Common.Interfaces;

public interface IClinicAdministrationScope
{
    IQueryable<Organization> GetManageableOrganizations(
        ClaimsPrincipal principal);

    IQueryable<Branch> GetManageableBranches(
        ClaimsPrincipal principal);

    Task<bool> CanManageOrganizationAsync(
        ClaimsPrincipal principal,
        Guid organizationId,
        CancellationToken cancellationToken = default);

    Task<bool> CanManageBranchAsync(
        ClaimsPrincipal principal,
        Guid organizationId,
        Guid branchId,
        CancellationToken cancellationToken = default);
}