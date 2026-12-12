using Cognantic.Application.Common;
using Cognantic.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Cognantic.Application.Features.Admin.WithdrawalApproval;

// ── DTOs ──────────────────────────────────────────────────────────
public class WithdrawalRequestDto
{
    public Guid WithdrawalId { get; set; }
    public Guid ClinicianId { get; set; }
    public string ClinicianName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string PayoutMethod { get; set; } = string.Empty;
    public string PayoutDetails { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? AdminNotes { get; set; }
    public string? ProcessedAt { get; set; }
    public string CreatedTime { get; set; } = string.Empty;
}

// ── Get Withdrawal Requests ───────────────────────────────────────
public class Admin_GetWithdrawalRequestsRequest
    : IRequest<Result<List<WithdrawalRequestDto>>>
{
    public bool PendingOnly { get; set; } = true;
}

public class Admin_GetWithdrawalRequestsHandler
    : IRequestHandler<Admin_GetWithdrawalRequestsRequest, Result<List<WithdrawalRequestDto>>>
{
    private readonly ICognanticDbContext _context;
    public Admin_GetWithdrawalRequestsHandler(ICognanticDbContext context) => _context = context;

    public async Task<Result<List<WithdrawalRequestDto>>> Handle(
        Admin_GetWithdrawalRequestsRequest request, CancellationToken ct)
    {
        var query = _context.WithdrawalRequests
            .Include(w => w.Clinician)
            .AsQueryable();

        if (request.PendingOnly)
            query = query.Where(w => w.Status == "Pending");

        var items = await query
            .OrderByDescending(w => w.CreatedTime)
            .ToListAsync(ct);

        var result = items.Select(w => new WithdrawalRequestDto
        {
            WithdrawalId = w.WithdrawalId,
            ClinicianId = w.ClinicianId,
            ClinicianName = w.Clinician?.Name ?? "Unknown",
            Amount = w.Amount,
            PayoutMethod = w.PayoutMethod,
            PayoutDetails = w.PayoutDetails,
            Status = w.Status,
            AdminNotes = w.AdminNotes,
            ProcessedAt = w.ProcessedAt?.ToString("o"),
            CreatedTime = w.CreatedTime.ToString("o"),
        }).ToList();

        return Result<List<WithdrawalRequestDto>>.Success(result);
    }
}

// ── Process Withdrawal Action ────────────────────────────────────
public class Admin_WithdrawalActionRequest
    : IRequest<Result<Admin_WithdrawalActionResponse>>
{
    public Guid WithdrawalId { get; set; }
    public bool Approve { get; set; }
    public string? AdminNotes { get; set; }
}

public class Admin_WithdrawalActionResponse
{
    public Guid WithdrawalId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string ProcessedAt { get; set; } = string.Empty;
}

public class Admin_WithdrawalActionHandler
    : IRequestHandler<Admin_WithdrawalActionRequest, Result<Admin_WithdrawalActionResponse>>
{
    private readonly ICognanticDbContext _context;
    public Admin_WithdrawalActionHandler(ICognanticDbContext context) => _context = context;

    public async Task<Result<Admin_WithdrawalActionResponse>> Handle(
        Admin_WithdrawalActionRequest request, CancellationToken ct)
    {
        var withdrawal = await _context.WithdrawalRequests
            .FirstOrDefaultAsync(w => w.WithdrawalId == request.WithdrawalId, ct);

        if (withdrawal is null)
            return Result<Admin_WithdrawalActionResponse>.Failure("Withdrawal request not found.");

        if (withdrawal.Status != "Pending")
            return Result<Admin_WithdrawalActionResponse>.Failure(
                $"Cannot process a request with status '{withdrawal.Status}'.");

        var wallet = await _context.Wallets
            .FirstOrDefaultAsync(w => w.UserId == withdrawal.ClinicianId, ct);

        if (wallet is null)
            return Result<Admin_WithdrawalActionResponse>.Failure("Clinician wallet not found.");

        var now = DateTime.UtcNow;

        if (request.Approve)
        {
            // Deduct from balance and release from escrow
            wallet.Balance -= withdrawal.Amount;
            wallet.EscrowBalance -= withdrawal.Amount;
            withdrawal.Status = "Transferred";

            _context.WalletTransactions.Add(new Domain.Entities.WalletTransaction
            {
                TransactionId = Guid.NewGuid(),
                WalletId = wallet.WalletId,
                TransactionType = "Withdrawal",
                Direction = "Debit",
                Amount = withdrawal.Amount,
                BalanceAfter = wallet.Balance,
                Description = $"Withdrawal transferred via {withdrawal.PayoutMethod}",
                Status = "Completed",
                CreatedBy = "Admin",
            });
        }
        else
        {
            // Reject — release escrow back to available balance
            wallet.EscrowBalance -= withdrawal.Amount;
            withdrawal.Status = "Rejected";

            _context.WalletTransactions.Add(new Domain.Entities.WalletTransaction
            {
                TransactionId = Guid.NewGuid(),
                WalletId = wallet.WalletId,
                TransactionType = "Refund",
                Direction = "Credit",
                Amount = withdrawal.Amount,
                BalanceAfter = wallet.Balance,
                Description = "Withdrawal request rejected — funds restored",
                Status = "Completed",
                CreatedBy = "Admin",
            });
        }

        withdrawal.AdminNotes = request.AdminNotes;
        withdrawal.ProcessedAt = now;
        withdrawal.ProcessedBy = "Admin";

        await _context.SaveChangesAsync(ct);

        return Result<Admin_WithdrawalActionResponse>.Success(new Admin_WithdrawalActionResponse
        {
            WithdrawalId = withdrawal.WithdrawalId,
            Status = withdrawal.Status,
            ProcessedAt = now.ToString("o"),
        });
    }
}