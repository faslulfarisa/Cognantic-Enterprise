using System.ComponentModel.DataAnnotations;

namespace Cognantic.Domain.Entities;

public class WithdrawalRequest
{
    [Key]
    public Guid WithdrawalId { get; set; } = Guid.NewGuid();

    public Guid ClinicianId { get; set; }
    public virtual Clinician Clinician { get; set; } = null!;

    public decimal Amount { get; set; }
    public string PayoutMethod { get; set; } = "UPI";    // UPI, BankTransfer
    public string PayoutDetails { get; set; } = string.Empty; // UPI ID or account details

    public string Status { get; set; } = "Pending";      // Pending, Transferred, Rejected
    public string? AdminNotes { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public string? ProcessedBy { get; set; }
    public string? GatewayReference { get; set; }

    public DateTime CreatedTime { get; set; } = DateTime.UtcNow;
    public byte[]? RowVersion { get; set; }
}