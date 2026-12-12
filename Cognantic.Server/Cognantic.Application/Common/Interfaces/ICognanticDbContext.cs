using Microsoft.EntityFrameworkCore;
using Cognantic.Domain.Entities;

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
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}