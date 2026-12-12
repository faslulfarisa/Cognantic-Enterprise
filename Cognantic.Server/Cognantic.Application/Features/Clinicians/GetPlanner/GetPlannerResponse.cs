namespace Cognantic.Application.Features.Clinicians.GetPlanner;

public class GetPlannerResponse
{
    public Guid ClinicianId { get; set; }
    public string ClinicianName { get; set; } = string.Empty;
    public string Specialty { get; set; } = string.Empty;
    public int TotalSessionsToday { get; set; }
    public int PendingRequestCount { get; set; }

    public List<PlannerSessionDto> TodaysSchedule { get; set; } = new();
    public List<PendingMatchDto> PendingMatches { get; set; } = new();
}

public class PlannerSessionDto
{
    public Guid SessionId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public DateTime Time { get; set; }
    public string SessionType { get; set; } = "CBT Session";
    public string Status { get; set; } = string.Empty;
    public string? Notes { get; set; }
}

public class PendingMatchDto
{
    public Guid MatchId { get; set; }
    public Guid PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public string PatientNarrativeSnippet { get; set; } = string.Empty;
    public double MatchScore { get; set; }
    public string MatchReason { get; set; } = string.Empty;
    public string RequestedSlot { get; set; } = string.Empty;
}