using MediatR;
using Microsoft.EntityFrameworkCore;
using Cognantic.Application.Common;
using Cognantic.Application.Common.Interfaces;

namespace Cognantic.Application.Features.Clinicians.GetAvailableSlots;

public class GetAvailableSlotsHandler
    : IRequestHandler<GetAvailableSlotRequest, Result<List<AvailableSlotResponse>>>
{
    private readonly ICognanticDbContext _context;

    public GetAvailableSlotsHandler(ICognanticDbContext context) => _context = context;

    public async Task<Result<List<AvailableSlotResponse>>> Handle(
        GetAvailableSlotRequest request, CancellationToken cancellationToken)
    {
        // 1. Verify clinician exists
        var clinicianExists = await _context.Clinician
            .AnyAsync(c => c.Id == request.ClinicianId, cancellationToken);

        if (!clinicianExists)
            return Result<List<AvailableSlotResponse>>.Failure("Clinician not found.");

        // 2. Normalise the requested date to midnight UTC
        //    Frontend sends "2026-03-26" → ASP.NET parses as 2026-03-26T00:00:00
        //    Use .Date to strip any time component safely
        var requestedDate = request.Date.Date;

        // 3. Find already-booked slots for this clinician on this date
        var bookedTimes = await _context.Session
            .Where(s =>
                s.ClinicianId == request.ClinicianId &&
                s.SessionDate.Date == requestedDate &&
                s.Status != "Cancelled")
            .Select(s => s.SessionDate)
            .ToListAsync(cancellationToken);

        // 4. Generate hourly slots 9 AM → 5 PM (8 slots)
        var slots = new List<AvailableSlotResponse>();

        for (int hour = 9; hour < 17; hour++)
        {
            var slotStart = requestedDate.AddHours(hour);
            var slotEnd = slotStart.AddHours(1);

            // A slot is booked if any existing session starts within the same hour
            bool isBooked = bookedTimes.Any(bt => bt.Hour == hour && bt.Date == requestedDate);

            slots.Add(new AvailableSlotResponse
            {
                StartTime = slotStart,
                EndTime = slotEnd,
                IsAvailable = !isBooked,
            });
        }

        // Return ALL slots with IsAvailable flag so frontend can show
        // a full grid and grey out booked ones if desired.
        // For now we only return available slots (matching previous behaviour).
        var availableSlots = slots.Where(s => s.IsAvailable).ToList();

        return Result<List<AvailableSlotResponse>>.Success(availableSlots);
    }
}