namespace Cognantic.Application.Features.Admin.GetStats;

public class AdminStatsResponse
{
    // Platform Totals
    public int TotalPatients { get; set; }
    public int TotalClinicians { get; set; }
    public int TotalSessions { get; set; }

    // Financials
    public decimal TotalRevenue { get; set; }

    // Growth/Activity
    public int NewUsersThisMonth { get; set; }
    public double AverageMatchScore { get; set; }

    // Status breakdown
    public Dictionary<string, int> SessionsByStatus { get; set; } = new();
}