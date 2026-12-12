using System;

public class Booking_CreateResponse
{
    public Guid SessionId { get; set; }
    public string Status { get; set; } = "Scheduled";
    public string ConfirmationCode { get; set; } = string.Empty;
    public string? MeetLink { get; set; }
}