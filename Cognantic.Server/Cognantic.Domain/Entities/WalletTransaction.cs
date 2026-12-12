using System.ComponentModel.DataAnnotations;

namespace Cognantic.Domain.Entities;

public class WalletTransaction
{
    [Key]
    public Guid TransactionId { get; set; } = Guid.NewGuid();

    public Guid WalletId { get; set; }
    public virtual Wallet Wallet { get; set; } = null!;

    public Guid? SessionId { get; set; }           // link to session if applicable
    public virtual Session? Session { get; set; }

    public string TransactionType { get; set; } = string.Empty;  // TopUp, BookingHold, SessionPayout, Withdrawal, OvertimeDebit
    public string Direction { get; set; } = string.Empty;        // "Credit" or "Debit"
    public decimal Amount { get; set; }
    public decimal BalanceAfter { get; set; }

    public string? Description { get; set; }
    public string Status { get; set; } = "Completed";            // Completed, Pending, Failed
    public DateTime CreatedTime { get; set; } = DateTime.UtcNow;
    public string CreatedBy { get; set; } = "System";
}