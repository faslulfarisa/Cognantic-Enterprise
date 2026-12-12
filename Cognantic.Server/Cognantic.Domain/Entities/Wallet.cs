using System.ComponentModel.DataAnnotations;

namespace Cognantic.Domain.Entities;

public class Wallet
{
    [Key]
    public Guid WalletId { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }               // Patient or Clinician
    public virtual User User { get; set; } = null!;

    public string OwnerType { get; set; } = string.Empty;   // "patient" or "clinician"

    public decimal Balance { get; set; } = 0m;
    public decimal EscrowBalance { get; set; } = 0m;        // held for upcoming sessions

    public bool IsActive { get; set; } = true;
    public DateTime CreatedTime { get; set; } = DateTime.UtcNow;
    public byte[]? RowVersion { get; set; }

    public virtual ICollection<WalletTransaction> Transactions { get; set; } = new List<WalletTransaction>();
}