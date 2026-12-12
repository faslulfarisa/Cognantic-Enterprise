using MediatR;
using Microsoft.EntityFrameworkCore;
using Cognantic.Application.Common;
using Cognantic.Application.Common.Interfaces;
using Cognantic.Domain.Entities;

namespace Cognantic.Application.Features.Sessions;

public class Booking_CreateHandler
    : IRequestHandler<Booking_CreateRequest, Result<Booking_CreateResponse>>
{
    private readonly ICognanticDbContext _context;

    public Booking_CreateHandler(ICognanticDbContext context)
    {
        _context = context;
    }

    public async Task<Result<Booking_CreateResponse>> Handle(
        Booking_CreateRequest request,
        CancellationToken cancellationToken)
    {
        // 1. Find Patient
        var patient = await _context.Patients
            .Include(p => p.User)
            .FirstOrDefaultAsync(p => p.UserId == request.PatientId, cancellationToken);

        if (patient == null)
            return Result<Booking_CreateResponse>.Failure("Patient not found.");

        // 2. Find Clinician
        var clinician = await _context.Clinician
            .FirstOrDefaultAsync(c => c.Id == request.ClinicianId, cancellationToken);

        if (clinician == null)
            return Result<Booking_CreateResponse>.Failure("Clinician not found.");

        // 3. Conflict Check
        var isConflict = await _context.Session.AnyAsync(s =>
            s.ClinicianId == request.ClinicianId &&
            s.SessionDate == request.SessionDate &&
            s.Status != "Cancelled",
            cancellationToken);

        if (isConflict)
            return Result<Booking_CreateResponse>.Failure("This slot was just booked by someone else.");

        // 4. Ensure Wallet Exists
        var wallet = await _context.Wallets
            .FirstOrDefaultAsync(w => w.UserId == request.PatientId, cancellationToken);

        if (wallet == null)
        {
            wallet = new Domain.Entities.Wallet
            {
                WalletId = Guid.NewGuid(),
                UserId = request.PatientId,
                OwnerType = "patient",
                Balance = 0,
                EscrowBalance = 0
            };
            _context.Wallets.Add(wallet);
        }

        var available = wallet.Balance - wallet.EscrowBalance;

        if (available < request.Amount)
            return Result<Booking_CreateResponse>
                .Failure($"Insufficient wallet balance. Available: ₹{available}");

        // 5. Hold Amount in Escrow
        wallet.EscrowBalance += request.Amount;

        // 6. Generate Confirmation Code
        var confirmationCode = $"CNF-{DateTime.UtcNow:yyyyMMdd}-{new Random().Next(10000, 99999)}";

        // 7. Create Session (Zoom link is already set by controller if needed)
        var session = new Session
        {
            Id = Guid.NewGuid(),
            PatientId = patient.Id,
            ClinicianId = clinician.Id,
            SessionDate = request.SessionDate,
            SessionType = $"{clinician.Specialty} Session",
            Status = "Scheduled",
            Amount = request.Amount,
            Notes = request.Notes ?? string.Empty,
            MeetLink = request.MeetLink,          // Provided by controller
            ConfirmationCode = confirmationCode,
            IsActive = true,
            CreatedTime = DateTime.UtcNow,
            CreatedBy = patient.User?.Email ?? "System",
            SessionId = Guid.NewGuid().ToString()
        };

        _context.Session.Add(session);

        // 8. Wallet Transaction Log
        _context.WalletTransactions.Add(new WalletTransaction
        {
            TransactionId = Guid.NewGuid(),
            WalletId = wallet.WalletId,
            SessionId = session.Id,
            TransactionType = "BookingHold",
            Direction = "Debit",
            Amount = request.Amount,
            BalanceAfter = wallet.Balance - wallet.EscrowBalance,
            Description = $"Escrow hold for session on {request.SessionDate:d}",
            Status = "Pending",
            CreatedBy = "System_Booking"
        });

        // 9. Save Changes
        await _context.SaveChangesAsync(cancellationToken);

        // 10. Return Response
        return Result<Booking_CreateResponse>.Success(new Booking_CreateResponse
        {
            SessionId = session.Id,
            Status = "Scheduled",
            ConfirmationCode = confirmationCode,
            MeetLink = request.MeetLink
        });
    }
}