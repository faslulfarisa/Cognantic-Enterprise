using Cognantic.Application.Common;
using Cognantic.Application.Common.Interfaces;
using Cognantic.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Cognantic.Application.Features.Wallet.TopUp;

public class Wallet_TopUpRequest : IRequest<Result<Wallet_TopUpResponse>>
{
    public Guid UserId { get; set; }
    public decimal Amount { get; set; }
    public string PaymentMethod { get; set; } = "UPI";
    public string? GatewayReference { get; set; }
}

public class Wallet_TopUpResponse
{
    public Guid WalletId { get; set; }
    public decimal NewBalance { get; set; }
    public Guid TransactionId { get; set; }
}

public class Wallet_TopUpHandler : IRequestHandler<Wallet_TopUpRequest, Result<Wallet_TopUpResponse>>
{
    private readonly ICognanticDbContext _context;

    public Wallet_TopUpHandler(ICognanticDbContext context) => _context = context;

    public async Task<Result<Wallet_TopUpResponse>> Handle(Wallet_TopUpRequest request, CancellationToken ct)
    {
        if (request.Amount <= 0)
            return Result<Wallet_TopUpResponse>.Failure("Amount must be greater than zero.");

        var wallet = await _context.Wallets.FirstOrDefaultAsync(w => w.UserId == request.UserId, ct);
        if (wallet == null)
        {
            wallet = new Domain.Entities.Wallet
            {
                WalletId = Guid.NewGuid(),
                UserId = request.UserId,
                OwnerType = "patient",
                Balance = 0
            };
            _context.Wallets.Add(wallet);
        }

        wallet.Balance += request.Amount;

        var tx = new WalletTransaction
        {
            TransactionId = Guid.NewGuid(),
            WalletId = wallet.WalletId,
            TransactionType = "TopUp",
            Direction = "Credit",
            Amount = request.Amount,
            BalanceAfter = wallet.Balance,
            Description = $"Top-up via {request.PaymentMethod}" + (request.GatewayReference != null ? $" | Ref: {request.GatewayReference}" : ""),
            Status = "Completed",
            CreatedBy = "Patient"
        };
        _context.WalletTransactions.Add(tx);

        await _context.SaveChangesAsync(ct);

        return Result<Wallet_TopUpResponse>.Success(new Wallet_TopUpResponse
        {
            WalletId = wallet.WalletId,
            NewBalance = wallet.Balance,
            TransactionId = tx.TransactionId
        });
    }
}