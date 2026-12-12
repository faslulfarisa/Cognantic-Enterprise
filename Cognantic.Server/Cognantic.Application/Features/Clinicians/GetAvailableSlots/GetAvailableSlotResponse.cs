namespace Cognantic.Application.Features.Clinicians.GetAvailableSlots;

public class AvailableSlotResponse
{
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public bool IsAvailable { get; set; } = true;  // frontend filters on this field name

    // Keep IsBooked for backward compat but derive it
    public bool IsBooked => !IsAvailable;
}