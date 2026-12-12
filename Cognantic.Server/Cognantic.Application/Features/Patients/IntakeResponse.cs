public class IntakeResponse
{
    public Guid PatientId { get; set; }
    public string MRNo { get; set; } = string.Empty;
    public string Status { get; set; } = "Active"; // Added for UI state
    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;
}