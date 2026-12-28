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
    internal async Task<Guid?> ProvisionOrganizationWithInitialAdminAsync(
    string organizationName,
    string fullName,
    string email,
    string operatorReference,
    Guid correlationId,
    DateTimeOffset? effectiveToUtc,
    CancellationToken cancellationToken = default)
{
    organizationName = organizationName?.Trim() ?? string.Empty;
    fullName = fullName?.Trim() ?? string.Empty;
    email = email?.Trim() ?? string.Empty;
    operatorReference = operatorReference?.Trim() ?? string.Empty;

    var now = DateTimeOffset.UtcNow;

    if (string.IsNullOrWhiteSpace(organizationName) ||
        organizationName.Length > 150 ||
        string.IsNullOrWhiteSpace(fullName) ||
        fullName.Length > 100 ||
        string.IsNullOrWhiteSpace(email) ||
        email.Length > 256 ||
        !new System.ComponentModel.DataAnnotations
            .EmailAddressAttribute().IsValid(email) ||
        string.IsNullOrWhiteSpace(operatorReference) ||
        operatorReference.Length > 128 ||
        correlationId == Guid.Empty ||
        (effectiveToUtc.HasValue &&
         effectiveToUtc.Value <= now))
    {
        return null;
    }

    await using var transaction =
        await _context.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable,
            cancellationToken);

    var existingUser =
        await _userManager.FindByEmailAsync(email);

    if (existingUser != null)
    {
        return null;
    }

    var organization = new Organization
    {
        Name = organizationName,
        IsActive = true,
        CreatedBy = operatorReference
    };

    var administrator = new ApplicationUser
    {
        UserName = email,
        Email = email,
        FullName = fullName,
        IsActive = true,
        RequiresEnrollment = true,
        EmailConfirmed = false,
        LockoutEnabled = true,
        TwoFactorEnabled = false
    };

    var result = await _userManager.CreateAsync(
        administrator);

    if (!result.Succeeded)
    {
        await transaction.RollbackAsync(
            cancellationToken);

        _context.ChangeTracker.Clear();

        return null;
    }

    var grant = new StaffRoleGrant
    {
        IdentityUserId = administrator.Id,
        OrganizationId = organization.Id,
        BranchId = null,
        Role = StaffRole.OrganizationAdmin,
        EffectiveFromUtc = now,
        EffectiveToUtc = effectiveToUtc,
        IsActive = true,
        CreatedBy = operatorReference
    };

    _context.Organizations.Add(organization);
    _context.StaffRoleGrants.Add(grant);

    await _context.SaveChangesAsync(
        cancellationToken);

    _context.SecurityAuditEvents.Add(
        new SecurityAuditEvent
        {
            OccurredAtUtc = now,
            OrganizationId = organization.Id,
            Action = "OrganizationAdministratorProvisioned",
            ResourceType = "StaffRoleGrant",
            ResourceId = grant.Id,
            ResourceVersion = grant.RowVersion,
            Outcome = AuditOutcome.Succeeded,
            CorrelationId = correlationId.ToString("N")
        });

    await _context.SaveChangesAsync(
        cancellationToken);

    await transaction.CommitAsync(
        cancellationToken);

    return administrator.Id;
}
internal async Task<Guid?> ReissueExpiredSyntheticAdminGrantAsync(
    string email,
    string operatorReference,
    Guid correlationId,
    CancellationToken cancellationToken = default)
{
    email = email?.Trim() ?? string.Empty;

    var now = DateTimeOffset.UtcNow;
    var connection = _context.Database.GetDbConnection();

    if (!string.Equals(
            connection.DataSource,
            @".\SQLEXPRESS",
            StringComparison.OrdinalIgnoreCase) ||
        !string.Equals(
            connection.Database,
            "CognanticP01_Clean",
            StringComparison.OrdinalIgnoreCase) ||
        !email.EndsWith(
            "@example.invalid",
            StringComparison.OrdinalIgnoreCase) ||
        string.IsNullOrWhiteSpace(operatorReference) ||
        operatorReference.Length > 128 ||
        correlationId == Guid.Empty)
    {
        return null;
    }

    await using var transaction =
        await _context.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable,
            cancellationToken);

    var user = await _userManager.FindByEmailAsync(email);

    if (user == null ||
        !user.IsActive ||
        !user.EmailConfirmed ||
        user.RequiresEnrollment ||
        user.PasswordHash == null)
    {
        return null;
    }

    var grants = await _context.StaffRoleGrants
        .Where(g =>
            g.IdentityUserId == user.Id &&
            g.Role == StaffRole.OrganizationAdmin &&
            g.BranchId == null &&
            g.IsActive)
        .ToListAsync(cancellationToken);

    if (grants.Count != 1)
    {
        return null;
    }

    var expiredGrant = grants[0];

    if (expiredGrant.CreatedBy != operatorReference ||
        expiredGrant.EffectiveFromUtc > now ||
        !expiredGrant.EffectiveToUtc.HasValue ||
        expiredGrant.EffectiveToUtc.Value > now)
    {
        return null;
    }

    var organizationActive =
        await _context.Organizations.AnyAsync(
            o => o.Id == expiredGrant.OrganizationId &&
                 o.IsActive,
            cancellationToken);

    var identityVerified =
        await _context.SecurityAuditEvents.AnyAsync(
            a => a.ResourceId == user.Id &&
                 a.OrganizationId == expiredGrant.OrganizationId &&
                 a.Action == "SyntheticIdentityVerification" &&
                 a.Outcome == AuditOutcome.Succeeded,
            cancellationToken);

    if (!organizationActive || !identityVerified)
    {
        return null;
    }

    // Preserve and retire the expired grant.
    expiredGrant.IsActive = false;

    await _context.SaveChangesAsync(cancellationToken);

    var replacementGrant = new StaffRoleGrant
    {
        IdentityUserId = user.Id,
        OrganizationId = expiredGrant.OrganizationId,
        BranchId = null,
        Role = StaffRole.OrganizationAdmin,
        EffectiveFromUtc = now,
        EffectiveToUtc = now.AddDays(1),
        IsActive = true,
        CreatedBy = operatorReference
    };

    _context.StaffRoleGrants.Add(replacementGrant);

    await _context.SaveChangesAsync(cancellationToken);

    _context.SecurityAuditEvents.AddRange(
        new SecurityAuditEvent
        {
            OccurredAtUtc = now,
            OrganizationId = expiredGrant.OrganizationId,
            Action = "SyntheticExpiredAdminGrantRetired",
            ResourceType = "StaffRoleGrant",
            ResourceId = expiredGrant.Id,
            ResourceVersion = expiredGrant.RowVersion,
            Outcome = AuditOutcome.Succeeded,
            CorrelationId = correlationId.ToString("N")
        },
        new SecurityAuditEvent
        {
            OccurredAtUtc = now,
            OrganizationId = replacementGrant.OrganizationId,
            Action = "SyntheticAdminGrantReissued",
            ResourceType = "StaffRoleGrant",
            ResourceId = replacementGrant.Id,
            ResourceVersion = replacementGrant.RowVersion,
            Outcome = AuditOutcome.Succeeded,
            CorrelationId = correlationId.ToString("N")
        });

    await _context.SaveChangesAsync(cancellationToken);

    await transaction.CommitAsync(cancellationToken);

    return replacementGrant.Id;
}
internal async Task<Guid?> RevokeSyntheticQualificationAdminGrantAsync(
    string operatorReference,
    Guid correlationId,
    CancellationToken cancellationToken = default)
{
    const string email = "admin-p01-b@example.invalid";

    var connection = _context.Database.GetDbConnection();

    if (!string.Equals(
            connection.DataSource,
            @".\SQLEXPRESS",
            StringComparison.OrdinalIgnoreCase) ||
        !string.Equals(
            connection.Database,
            "CognanticP01_Clean",
            StringComparison.OrdinalIgnoreCase) ||
        string.IsNullOrWhiteSpace(operatorReference) ||
        operatorReference.Length > 128 ||
        correlationId == Guid.Empty)
    {
        return null;
    }

    await using var transaction =
        await _context.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable,
            cancellationToken);

    var user = await _userManager.FindByEmailAsync(email);

    if (user == null ||
        !user.IsActive ||
        !user.EmailConfirmed ||
        user.RequiresEnrollment ||
        user.PasswordHash == null)
    {
        return null;
    }

    var now = DateTimeOffset.UtcNow;

    var grants = await _context.StaffRoleGrants
        .Where(g =>
            g.IdentityUserId == user.Id &&
            g.IsActive)
        .ToListAsync(cancellationToken);

    if (grants.Count != 1)
    {
        return null;
    }

    var grant = grants[0];

    if (grant.Role != StaffRole.OrganizationAdmin ||
        grant.BranchId != null ||
        grant.CreatedBy != operatorReference ||
        grant.EffectiveFromUtc > now ||
        !grant.EffectiveToUtc.HasValue ||
        grant.EffectiveToUtc.Value <= now)
    {
        return null;
    }

    var organizationValid =
        await _context.Organizations.AnyAsync(
            o => o.Id == grant.OrganizationId &&
                 o.Name == "P01 Test Clinic B" &&
                 o.IsActive,
            cancellationToken);

    var identityVerified =
        await _context.SecurityAuditEvents.AnyAsync(
            a => a.ResourceId == user.Id &&
                 a.OrganizationId == grant.OrganizationId &&
                 a.Action == "SyntheticIdentityVerification" &&
                 a.Outcome == AuditOutcome.Succeeded,
            cancellationToken);

    var grantReissued =
        await _context.SecurityAuditEvents.AnyAsync(
            a => a.ResourceId == grant.Id &&
                 a.OrganizationId == grant.OrganizationId &&
                 a.Action == "SyntheticAdminGrantReissued" &&
                 a.Outcome == AuditOutcome.Succeeded,
            cancellationToken);

    var activeSession =
        await _context.AuthSessions.AnyAsync(
            s => s.IdentityUserId == user.Id &&
                 s.IsActive &&
                 s.RevokedAtUtc == null &&
                 s.IssuedAtUtc <= now &&
                 s.ExpiresAtUtc > now,
            cancellationToken);

    if (!organizationValid ||
        !identityVerified ||
        !grantReissued ||
        !activeSession)
    {
        return null;
    }

    // Revoke the current grant without changing the session
    // or deleting the grant's historical record.
    grant.IsActive = false;

    await _context.SaveChangesAsync(cancellationToken);

    _context.SecurityAuditEvents.Add(
        new SecurityAuditEvent
        {
            OccurredAtUtc = now,
            OrganizationId = grant.OrganizationId,
            Action = "SyntheticActiveAdminGrantRevoked",
            ResourceType = "StaffRoleGrant",
            ResourceId = grant.Id,
            ResourceVersion = grant.RowVersion,
            Outcome = AuditOutcome.Succeeded,
            CorrelationId = correlationId.ToString("N")
        });

    await _context.SaveChangesAsync(cancellationToken);

    await transaction.CommitAsync(cancellationToken);

    return grant.Id;
}
internal async Task<Guid?> ProvisionSyntheticClinicianProfileAsync(
    string administratorEmail,
    string clinicianEmail,
    string displayName,
    string operatorReference,
    Guid correlationId,
    CancellationToken cancellationToken = default)
{
    administratorEmail =
        administratorEmail?.Trim() ?? string.Empty;

    clinicianEmail =
        clinicianEmail?.Trim() ?? string.Empty;

    displayName =
        displayName?.Trim() ?? string.Empty;

    var connection = _context.Database.GetDbConnection();
    var now = DateTimeOffset.UtcNow;

    if (!string.Equals(
            connection.DataSource,
            @".\SQLEXPRESS",
            StringComparison.OrdinalIgnoreCase) ||
        !string.Equals(
            connection.Database,
            "CognanticP01_Clean",
            StringComparison.OrdinalIgnoreCase) ||
        !administratorEmail.EndsWith(
            "@example.invalid",
            StringComparison.OrdinalIgnoreCase) ||
        !clinicianEmail.EndsWith(
            "@example.invalid",
            StringComparison.OrdinalIgnoreCase) ||
        clinicianEmail.Length > 256 ||
        !new System.ComponentModel.DataAnnotations
            .EmailAddressAttribute().IsValid(clinicianEmail) ||
        string.IsNullOrWhiteSpace(displayName) ||
        displayName.Length > 100 ||
        string.IsNullOrWhiteSpace(operatorReference) ||
        operatorReference.Length > 128 ||
        correlationId == Guid.Empty)
    {
        return null;
    }

    await using var transaction =
        await _context.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable,
            cancellationToken);

    var administrator =
        await _userManager.FindByEmailAsync(
            administratorEmail);

    if (administrator == null ||
        !administrator.IsActive ||
        !administrator.EmailConfirmed ||
        administrator.RequiresEnrollment ||
        administrator.PasswordHash == null)
    {
        return null;
    }

    var organizationIds =
        await _context.StaffRoleGrants
            .Where(g =>
                g.IdentityUserId == administrator.Id &&
                g.Role == StaffRole.OrganizationAdmin &&
                g.BranchId == null &&
                g.IsActive &&
                g.CreatedBy == operatorReference &&
                g.EffectiveFromUtc <= now &&
                (g.EffectiveToUtc == null ||
                 g.EffectiveToUtc > now) &&
                _context.Organizations.Any(o =>
                    o.Id == g.OrganizationId &&
                    o.IsActive))
            .Select(g => g.OrganizationId)
            .Distinct()
            .Take(2)
            .ToListAsync(cancellationToken);

    if (organizationIds.Count != 1)
    {
        return null;
    }

    var organizationId = organizationIds[0];

    var identityVerified =
        await _context.SecurityAuditEvents.AnyAsync(
            a => a.ResourceId == administrator.Id &&
                 a.OrganizationId == organizationId &&
                 a.Action == "SyntheticIdentityVerification" &&
                 a.Outcome == AuditOutcome.Succeeded,
            cancellationToken);

    if (!identityVerified ||
        await _userManager.FindByEmailAsync(
            clinicianEmail) != null)
    {
        return null;
    }

    var clinician = new ApplicationUser
    {
        UserName = clinicianEmail,
        Email = clinicianEmail,
        FullName = displayName,
        IsActive = true,
        EmailConfirmed = false,
        RequiresEnrollment = true,
        LockoutEnabled = true,
        TwoFactorEnabled = false
    };

    var result =
        await _userManager.CreateAsync(clinician);

    if (!result.Succeeded)
    {
        await transaction.RollbackAsync(
            cancellationToken);

        _context.ChangeTracker.Clear();

        return null;
    }

    var profile = new ClinicianProfile
    {
        Id = Guid.NewGuid(),
        IdentityUserId = clinician.Id,
        OrganizationId = organizationId,
        DisplayName = displayName,
        IsActive = true,
        CreatedTime = DateTime.UtcNow,
        CreatedBy = operatorReference
    };

    _context.ClinicianProfiles.Add(profile);

    await _context.SaveChangesAsync(cancellationToken);

    _context.SecurityAuditEvents.AddRange(
        new SecurityAuditEvent
        {
            OccurredAtUtc = now,
            OrganizationId = organizationId,
            Action = "SyntheticClinicianIdentityProvisioned",
            ResourceType = "IdentityUser",
            ResourceId = clinician.Id,
            Outcome = AuditOutcome.Succeeded,
            CorrelationId = correlationId.ToString("N")
        },
        new SecurityAuditEvent
        {
            OccurredAtUtc = now,
            OrganizationId = organizationId,
            Action = "SyntheticClinicianProfileProvisioned",
            ResourceType = "ClinicianProfile",
            ResourceId = profile.Id,
            ResourceVersion = profile.RowVersion,
            Outcome = AuditOutcome.Succeeded,
            CorrelationId = correlationId.ToString("N")
        });

    await _context.SaveChangesAsync(cancellationToken);
    await transaction.CommitAsync(cancellationToken);

    return profile.Id;
}
internal async Task<Guid?> ProvisionSyntheticBranchStaffAsync(
    string administratorEmail,
    string staffEmail,
    string fullName,
    Guid branchId,
    StaffRole role,
    string operatorReference,
    Guid correlationId,
    CancellationToken cancellationToken = default)
{
    administratorEmail = administratorEmail?.Trim() ?? string.Empty;
    staffEmail = staffEmail?.Trim() ?? string.Empty;
    fullName = fullName?.Trim() ?? string.Empty;

    var connection = _context.Database.GetDbConnection();
    var now = DateTimeOffset.UtcNow;

    if (!string.Equals(
            connection.DataSource,
            @".\SQLEXPRESS",
            StringComparison.OrdinalIgnoreCase) ||
        !string.Equals(
            connection.Database,
            "CognanticP01_Clean",
            StringComparison.OrdinalIgnoreCase) ||
        !administratorEmail.EndsWith(
            "@example.invalid",
            StringComparison.OrdinalIgnoreCase) ||
        !staffEmail.EndsWith(
            "@example.invalid",
            StringComparison.OrdinalIgnoreCase) ||
        staffEmail.Length > 256 ||
        !new System.ComponentModel.DataAnnotations
            .EmailAddressAttribute().IsValid(staffEmail) ||
        string.IsNullOrWhiteSpace(fullName) ||
        fullName.Length > 100 ||
        branchId == Guid.Empty ||
        (role != StaffRole.BranchAdmin &&
         role != StaffRole.Receptionist) ||
        string.IsNullOrWhiteSpace(operatorReference) ||
        operatorReference.Length > 128 ||
        correlationId == Guid.Empty)
    {
        return null;
    }

    await using var transaction =
        await _context.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable,
            cancellationToken);

    var administrator =
        await _userManager.FindByEmailAsync(administratorEmail);

    if (administrator == null ||
        !administrator.IsActive ||
        !administrator.EmailConfirmed ||
        administrator.RequiresEnrollment ||
        administrator.PasswordHash == null)
    {
        return null;
    }

    var branch =
        await _context.Branches.SingleOrDefaultAsync(
            b => b.Id == branchId && b.IsActive,
            cancellationToken);

    if (branch == null)
    {
        return null;
    }

    var parentGrant =
        await _context.StaffRoleGrants.SingleOrDefaultAsync(
            g => g.IdentityUserId == administrator.Id &&
                 g.OrganizationId == branch.OrganizationId &&
                 g.Role == StaffRole.OrganizationAdmin &&
                 g.BranchId == null &&
                 g.IsActive &&
                 g.CreatedBy == operatorReference &&
                 g.EffectiveFromUtc <= now &&
                 (g.EffectiveToUtc == null ||
                  g.EffectiveToUtc > now) &&
                 _context.Organizations.Any(o =>
                     o.Id == g.OrganizationId &&
                     o.IsActive),
            cancellationToken);

    if (parentGrant == null)
    {
        return null;
    }

    var identityVerified =
        await _context.SecurityAuditEvents.AnyAsync(
            a => a.ResourceId == administrator.Id &&
                 a.OrganizationId == branch.OrganizationId &&
                 a.BranchId == null &&
                 a.Action == "SyntheticIdentityVerification" &&
                 a.Outcome == AuditOutcome.Succeeded,
            cancellationToken);

    if (!identityVerified ||
        await _userManager.FindByEmailAsync(staffEmail) != null)
    {
        return null;
    }

    var staff = new ApplicationUser
    {
        UserName = staffEmail,
        Email = staffEmail,
        FullName = fullName,
        IsActive = true,
        EmailConfirmed = false,
        RequiresEnrollment = true,
        LockoutEnabled = true,
        TwoFactorEnabled = false
    };

    var result = await _userManager.CreateAsync(staff);

    if (!result.Succeeded)
    {
        await transaction.RollbackAsync(cancellationToken);
        _context.ChangeTracker.Clear();
        return null;
    }

    var effectiveToUtc = now.AddHours(24);

    if (parentGrant.EffectiveToUtc.HasValue &&
        parentGrant.EffectiveToUtc.Value < effectiveToUtc)
    {
        effectiveToUtc = parentGrant.EffectiveToUtc.Value;
    }

    var grant = new StaffRoleGrant
    {
        Id = Guid.NewGuid(),
        IdentityUserId = staff.Id,
        OrganizationId = branch.OrganizationId,
        BranchId = branch.Id,
        Role = role,
        EffectiveFromUtc = now,
        EffectiveToUtc = effectiveToUtc,
        IsActive = true,
        CreatedTime = DateTime.UtcNow,
        CreatedBy = operatorReference
    };

    _context.StaffRoleGrants.Add(grant);

    await _context.SaveChangesAsync(cancellationToken);

    _context.SecurityAuditEvents.AddRange(
        new SecurityAuditEvent
        {
            OccurredAtUtc = now,
            OrganizationId = branch.OrganizationId,
            BranchId = branch.Id,
            Action = "SyntheticStaffIdentityProvisioned",
            ResourceType = "IdentityUser",
            ResourceId = staff.Id,
            Outcome = AuditOutcome.Succeeded,
            CorrelationId = correlationId.ToString("N")
        },
        new SecurityAuditEvent
        {
            OccurredAtUtc = now,
            OrganizationId = branch.OrganizationId,
            BranchId = branch.Id,
            Action = "SyntheticStaffGrantProvisioned",
            ResourceType = "StaffRoleGrant",
            ResourceId = grant.Id,
            ResourceVersion = grant.RowVersion,
            Outcome = AuditOutcome.Succeeded,
            CorrelationId = correlationId.ToString("N")
        });

    await _context.SaveChangesAsync(cancellationToken);
    await transaction.CommitAsync(cancellationToken);

    return staff.Id;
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