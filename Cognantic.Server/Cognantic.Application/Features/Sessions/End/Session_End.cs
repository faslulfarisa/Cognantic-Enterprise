using MediatR;
using Microsoft.EntityFrameworkCore;
using Cognantic.Application.Common;
using Cognantic.Application.Common.Interfaces;
using Cognantic.Domain.Entities;

namespace Cognantic.Application.Features.Sessions.End;

public class Session_EndRequest : IRequest<Result<Session_EndResponse>>
{
    public Guid SessionId { get; set; }
    public Guid ClinicianId { get; set; }
}

public class Session_EndResponse
{
    public Guid SessionId { get; set; }
    public int OvertimeMinutes { get; set; }
    public decimal OvertimeCharged { get; set; }
    public decimal BaseAmount { get; set; }
    public decimal TotalCharged { get; set; }
    public string Message { get; set; } = string.Empty;
}

public class Session_EndHandler : IRequestHandler<Session_EndRequest, Result<Session_EndResponse>>
{
    private readonly ICognanticDbContext _context;
    private const int BaseDurationMinutes = 60;
    private const decimal PlatformCutPct = 0.15m;

    public Session_EndHandler(ICognanticDbContext context)
    {
        _context = context;
    }

    public async Task<Result<Session_EndResponse>> Handle(Session_EndRequest request, CancellationToken ct)
    {
        // Find session with related entities
        var session = await _context.Session
            .Include(s => s.Clinician)
            .Include(s => s.Patient)
            .FirstOrDefaultAsync(s => s.Id == request.SessionId, ct);

        if (session == null)
            return Result<Session_EndResponse>.Failure("Session not found.");

        // Verify the requesting clinician is the one assigned to the session
        if (session.ClinicianId != request.ClinicianId)
            return Result<Session_EndResponse>.Failure("Unauthorized: you are not the clinician for this session.");

        var now = DateTime.UtcNow;
        session.ActualEndTime = now;
        session.ActualStartTime ??= session.SessionDate;
        session.Status = "Completed";

        // Calculate overtime (duration beyond 60 minutes)
        var actualDuration = (now - session.ActualStartTime.Value).TotalMinutes;
        var overtimeMins = Math.Max(0, (int)Math.Floor(actualDuration) - BaseDurationMinutes);
        var overtimeBands = overtimeMins / 5;  // charge per 5-minute block
        decimal overtimeCharged = 0;

        if (overtimeBands > 0)
        {
            var hourlyRate = session.Clinician.HourlyRate ?? (session.Amount / BaseDurationMinutes * 60);
            var ratePerBand = Math.Round(hourlyRate / 12m, 2);  // 60min / 5min = 12 bands per hour
            overtimeCharged = ratePerBand * overtimeBands;

            // Deduct overtime from patient wallet
            var patientWallet = await GetOrCreateWallet(session.PatientId, "patient", ct);
            if (patientWallet.Balance < overtimeCharged)
                overtimeCharged = patientWallet.Balance;

            patientWallet.Balance -= overtimeCharged;
            _context.WalletTransactions.Add(new WalletTransaction
            {
                TransactionId = Guid.NewGuid(),
                WalletId = patientWallet.WalletId,
                SessionId = session.Id,
                TransactionType = "OvertimeDebit",
                Direction = "Debit",
                Amount = overtimeCharged,
                BalanceAfter = patientWallet.Balance,
                Description = $"Overtime {overtimeBands * 5} min",
                CreatedBy = "System_Overtime"
            });

            // Credit clinician for overtime (after platform cut)
            var clinicianWallet = await GetOrCreateWallet(session.ClinicianId, "clinician", ct);
            var clinicianShare = Math.Round(overtimeCharged * (1 - PlatformCutPct), 2);
            clinicianWallet.Balance += clinicianShare;
            _context.WalletTransactions.Add(new WalletTransaction
            {
                TransactionId = Guid.NewGuid(),
                WalletId = clinicianWallet.WalletId,
                SessionId = session.Id,
                TransactionType = "SessionPayout",
                Direction = "Credit",
                Amount = clinicianShare,
                BalanceAfter = clinicianWallet.Balance,
                Description = "Overtime payout",
                CreatedBy = "System_Overtime"
            });
        }

        // Release escrow and pay clinician for base session
        var patientBaseWallet = await GetOrCreateWallet(session.PatientId, "patient", ct);
        var clinicianBaseWallet = await GetOrCreateWallet(session.ClinicianId, "clinician", ct);

        if (patientBaseWallet.EscrowBalance >= session.Amount)
            patientBaseWallet.EscrowBalance -= session.Amount;

        var baseShare = Math.Round(session.Amount * (1 - PlatformCutPct), 2);
        clinicianBaseWallet.Balance += baseShare;

        _context.WalletTransactions.Add(new WalletTransaction
        {
            TransactionId = Guid.NewGuid(),
            WalletId = clinicianBaseWallet.WalletId,
            SessionId = session.Id,
            TransactionType = "SessionPayout",
            Direction = "Credit",
            Amount = baseShare,
            BalanceAfter = clinicianBaseWallet.Balance,
            Description = "Base session payout",
            CreatedBy = "System_SessionEnd"
        });

        session.OvertimeMinutes = overtimeBands * 5;
        session.OvertimeCharged = overtimeCharged;

        await _context.SaveChangesAsync(ct);

        return Result<Session_EndResponse>.Success(new Session_EndResponse
        {
            SessionId = session.Id,
            OvertimeMinutes = session.OvertimeMinutes,
            OvertimeCharged = overtimeCharged,
            BaseAmount = session.Amount,
            TotalCharged = session.Amount + overtimeCharged,
            Message = "Session ended successfully."
        });
    }

    private async Task<Domain.Entities.Wallet> GetOrCreateWallet(Guid userId, string ownerType, CancellationToken ct)
    {
        var wallet = await _context.Wallets.FirstOrDefaultAsync(w => w.UserId == userId, ct);
        if (wallet != null)
            return wallet;

        wallet = new Domain.Entities.Wallet
        {
            WalletId = Guid.NewGuid(),
            UserId = userId,
            OwnerType = ownerType,
            Balance = 0,
            EscrowBalance = 0,
            IsActive = true,
            CreatedTime = DateTime.UtcNow
        };
        _context.Wallets.Add(wallet);
        return wallet;
    }
}
