using System;
using System.Collections.Generic;
using System.Text;

public class MatchResponse
{
    public Guid MatchId { get; set; }
    public Guid ClinicianId { get; set; }
    public string ClinicianName { get; set; } = string.Empty;
    public string Specialty { get; set; } = string.Empty; 
    public string AvatarUrl { get; set; } = "/images/default-avatar.png"; 
    public double Score { get; set; }
    public string Reason { get; set; } = string.Empty;
}
