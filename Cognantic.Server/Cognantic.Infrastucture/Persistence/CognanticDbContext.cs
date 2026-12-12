
using Cognantic.Domain.Entities; // Assuming your Entities are here
using Microsoft.EntityFrameworkCore;
using Cognantic.Application.Common.Interfaces;
namespace Cognantic.Infrastructure.Persistence;

public class CognanticDbContext : DbContext, ICognanticDbContext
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
    

    public DbSet<User> Users { get; set; }
    public DbSet<Patient> Patients { get; set; }
    public DbSet<Clinician> Clinician { get; set; }
    public DbSet<Match> Match { get; set; }
    public DbSet<Session> Session { get; set; }
    public DbSet<Wallet> Wallets { get; set; }
    public DbSet<WalletTransaction> WalletTransactions { get; set; }
    public DbSet<WithdrawalRequest> WithdrawalRequests { get; set; }
    public DbSet<SystemAnalytics> SystemAnalytics { get; set; }
    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await base.SaveChangesAsync(cancellationToken);
    }
}