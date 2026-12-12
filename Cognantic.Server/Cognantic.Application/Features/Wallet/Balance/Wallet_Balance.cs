using Cognantic.Application.Common;
using Cognantic.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Cognantic.Application.Features.Wallet.Balance;

public class Wallet_BalanceRequest : IRequest<Result<Wallet_BalanceResponse>>
{
    public Guid UserId { get; set; }
}

public class Wallet_BalanceResponse
{
    public Guid WalletId { get; set; }
    public decimal Balance { get; set; }
    public decimal EscrowBalance { get; set; }
    public decimal Available { get; set; }
    public List<TransactionDto> RecentTransactions { get; set; } = new();
}

public class TransactionDto
{
    public Guid TransactionId { get; set; }
    public string TransactionType { get; set; } = string.Empty;
    public string Direction { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal BalanceAfter { get; set; }
    public string? Description { get; set; }
    public DateTime CreatedTime { get; set; }
}

public class Wallet_BalanceHandler : IRequestHandler<Wallet_BalanceRequest, Result<Wallet_BalanceResponse>>
{
    private readonly ICognanticDbContext _context;

    public Wallet_BalanceHandler(ICognanticDbContext context) => _context = context;

    public async Task<Result<Wallet_BalanceResponse>> Handle(Wallet_BalanceRequest request, CancellationToken ct)
    {
        var wallet = await _context.Wallets
            .Where(w => w.UserId == request.UserId)
            .Select(w => new Wallet_BalanceResponse
            {
                WalletId = w.WalletId,
                Balance = w.Balance,
                EscrowBalance = w.EscrowBalance,
                Available = w.Balance - w.EscrowBalance,
                RecentTransactions = w.Transactions
                    .OrderByDescending(t => t.CreatedTime)
                    .Take(20)
                    .Select(t => new TransactionDto
                    {
                        TransactionId = t.TransactionId,
                        TransactionType = t.TransactionType,
                        Direction = t.Direction,
                        Amount = t.Amount,
                        BalanceAfter = t.BalanceAfter,
                        Description = t.Description,
                        CreatedTime = t.CreatedTime
                    }).ToList()
            })
            .FirstOrDefaultAsync(ct);

        if (wallet == null)
            return Result<Wallet_BalanceResponse>.Success(new Wallet_BalanceResponse
            {
                Balance = 0,
                EscrowBalance = 0,
                Available = 0
            });

        return Result<Wallet_BalanceResponse>.Success(wallet);
    }
}