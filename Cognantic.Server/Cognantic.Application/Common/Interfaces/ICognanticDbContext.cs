using Microsoft.EntityFrameworkCore;
using Cognantic.Domain.Entities;
using Microsoft.EntityFrameworkCore.Storage;
namespace Cognantic.Application.Common.Interfaces;

public interface ICognanticDbContext
{
    DbSet<User> Users { get; }
    // Add other DbSets your project uses here (e.g., Patients, Clinicians)
    public DbSet<Patient> Patients { get; set; }
    public DbSet<Clinician> Clinician { get; set; }
    public DbSet<Match> Match { get; set; }
    public DbSet<Session> Session { get; set; }
    public DbSet<SystemAnalytics> SystemAnalytics { get; set; }
    DbSet<Wallet> Wallets { get; }
    DbSet<WalletTransaction> WalletTransactions { get; }
    DbSet<WithdrawalRequest> WithdrawalRequests { get; }
    DbSet<LegacyIdentityMapping> LegacyIdentityMappings { get; }

    DbSet<SecurityAuditEvent> SecurityAuditEvents { get; }

    // Clinic administration
    DbSet<Organization> Organizations { get; }
    DbSet<Branch> Branches { get; }
    DbSet<Department> Departments { get; }
    DbSet<ClinicService> ClinicServices { get; }
    DbSet<StaffRoleGrant> StaffRoleGrants { get; }
    DbSet<ClinicianProfile> ClinicianProfiles { get; }
    DbSet<ClinicianAssignment> ClinicianAssignments { get; }
    DbSet<ClinicPatientIdentity> ClinicPatientIdentities { get; }
    Task<IDbContextTransaction> BeginSerializableTransactionAsync(
    CancellationToken cancellationToken = default);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}