
using Cognantic.Domain.Entities; // Assuming your Entities are here
using Microsoft.EntityFrameworkCore;
using Cognantic.Application.Common.Interfaces;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Cognantic.Infrastructure.Identity;
namespace Cognantic.Infrastructure.Persistence;
using System.Data;
using Microsoft.EntityFrameworkCore.Storage;

public class CognanticDbContext
    : IdentityUserContext<ApplicationUser, Guid>, ICognanticDbContext
{
    public CognanticDbContext(DbContextOptions<CognanticDbContext> options) : base(options) { }
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("Cognantic");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CognanticDbContext).Assembly);
        modelBuilder.Entity<WithdrawalRequest>()
        .Property(w => w.Amount)
        .HasPrecision(18, 2); // total digits, decimal places
    }


    public DbSet<User> LegacyUsers { get; set; } = null!;

    DbSet<User> ICognanticDbContext.Users => LegacyUsers;
    public DbSet<Patient> Patients { get; set; }
    public DbSet<Clinician> Clinician { get; set; }
    public DbSet<Match> Match { get; set; }
    public DbSet<Session> Session { get; set; }
    public DbSet<Wallet> Wallets { get; set; }
    public DbSet<WalletTransaction> WalletTransactions { get; set; }
    public DbSet<WithdrawalRequest> WithdrawalRequests { get; set; }
    public DbSet<SystemAnalytics> SystemAnalytics { get; set; }

    public DbSet<Organization> Organizations { get; set; } = null!;

    public DbSet<Branch> Branches { get; set; } = null!;

    public DbSet<Department> Departments { get; set; } = null!;

    public DbSet<ClinicService> ClinicServices { get; set; } = null!;

    public DbSet<LegacyIdentityMapping> LegacyIdentityMappings { get; set; } = null!;

    public DbSet<StaffRoleGrant> StaffRoleGrants { get; set; } = null!;

    public DbSet<ClinicianProfile> ClinicianProfiles { get; set; } = null!;

    public DbSet<ClinicianAssignment> ClinicianAssignments { get; set; } = null!;

    public DbSet<ClinicPatientIdentity> ClinicPatientIdentities { get; set; } = null!;
    public DbSet<AuthSession> AuthSessions { get; set; } = null!;

    public DbSet<RecoveryChallenge> RecoveryChallenges { get; set; } = null!;

    public DbSet<SecurityAuditEvent> SecurityAuditEvents { get; set; } = null!;
    public Task<IDbContextTransaction> BeginSerializableTransactionAsync(
    CancellationToken cancellationToken = default)
{
    return Database.BeginTransactionAsync(
        IsolationLevel.Serializable,
        cancellationToken);
}
    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await base.SaveChangesAsync(cancellationToken);
    }
}