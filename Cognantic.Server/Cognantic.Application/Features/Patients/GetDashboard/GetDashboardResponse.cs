namespace Cognantic.Application.Features.Patients.GetDashboard;

public class GetDashboardResponse
{
    public string FullName { get; set; } = string.Empty;
    public string MRNo { get; set; } = string.Empty;
    public string CurrentStep { get; set; } = "Step 1 of 12";
    public int ResilienceScore { get; set; }

    // Active clinician from most recent booked session (null = no booking yet)
    public ActiveClinicianDto? ActiveClinician { get; set; }

    // All sessions split by time — frontend uses these to build the strips
    public List<SessionSummaryDto> UpcomingSessions { get; set; } = new();
    public List<SessionSummaryDto> PastSessions { get; set; } = new();

    // Recent AI matches
    public List<DashboardMatchDto> RecentMatches { get; set; } = new();
}

public class ActiveClinicianDto
{
    public Guid ClinicianId { get; set; }
    public string ClinicianName { get; set; } = string.Empty;
    public string Specialty { get; set; } = string.Empty;
    public string AvatarUrl { get; set; } = string.Empty;
    public string SessionType { get; set; } = string.Empty;
    // Next session date for the header label
    public DateTime? NextSessionDate { get; set; }
}

public class SessionSummaryDto
{
    public Guid SessionId { get; set; }
    public string ClinicianName { get; set; } = string.Empty;
    public string SessionType { get; set; } = string.Empty;
    public DateTime SessionDate { get; set; }
    public string Status { get; set; } = string.Empty;
}

public class DashboardMatchDto
{
    public Guid ClinicianId { get; set; }
    public string ClinicianName { get; set; } = string.Empty;
    public double MatchScore { get; set; }
    public string Specialty { get; set; } = string.Empty;
    public string AvatarUrl { get; set; } = string.Empty;
}