using Cognantic.Application.Common;
using Cognantic.Application.Common.Interfaces;
using Cognantic.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Cognantic.Application.Features.Wallet.Withdraw;

public class Wallet_WithdrawRequest : IRequest<Result<Wallet_WithdrawResponse>>
{
    public Guid ClinicianId { get; set; }
    public decimal Amount { get; set; }
    public string PayoutMethod { get; set; } = "UPI";
    public string PayoutDetails { get; set; } = string.Empty;
}

public class Wallet_WithdrawResponse
{
    public Guid WithdrawalId { get; set; }
    public decimal Amount { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}

public class Wallet_WithdrawHandler : IRequestHandler<Wallet_WithdrawRequest, Result<Wallet_WithdrawResponse>>
{
    private readonly ICognanticDbContext _context;

    public Wallet_WithdrawHandler(ICognanticDbContext context) => _context = context;

    public async Task<Result<Wallet_WithdrawResponse>> Handle(Wallet_WithdrawRequest request, CancellationToken ct)
    {
        if (request.Amount <= 0)
            return Result<Wallet_WithdrawResponse>.Failure("Amount must be greater than zero.");
        if (string.IsNullOrWhiteSpace(request.PayoutDetails))
            return Result<Wallet_WithdrawResponse>.Failure("Payout details are required.");

        var wallet = await _context.Wallets.FirstOrDefaultAsync(w => w.UserId == request.ClinicianId, ct);
        if (wallet == null || wallet.Balance < request.Amount)
            return Result<Wallet_WithdrawResponse>.Failure($"Insufficient balance. Available: ₹{wallet?.Balance ?? 0}");

        wallet.EscrowBalance += request.Amount;

        var withdrawal = new WithdrawalRequest
        {
            WithdrawalId = Guid.NewGuid(),
            ClinicianId = request.ClinicianId,
            Amount = request.Amount,
            PayoutMethod = request.PayoutMethod,
            PayoutDetails = request.PayoutDetails,
            Status = "Pending"
        };
        _context.WithdrawalRequests.Add(withdrawal);

        _context.WalletTransactions.Add(new WalletTransaction
        {
            TransactionId = Guid.NewGuid(),
            WalletId = wallet.WalletId,
            TransactionType = "Withdrawal",
            Direction = "Debit",
            Amount = request.Amount,
            BalanceAfter = wallet.Balance - request.Amount,
            Description = $"Withdrawal request via {request.PayoutMethod} — pending approval",
            Status = "Pending",
            CreatedBy = "Clinician"
        });

        await _context.SaveChangesAsync(ct);

        return Result<Wallet_WithdrawResponse>.Success(new Wallet_WithdrawResponse
        {
            WithdrawalId = withdrawal.WithdrawalId,
            Amount = withdrawal.Amount,
            Status = "Pending",
            Message = "Withdrawal request submitted for approval."
        });
    }
}