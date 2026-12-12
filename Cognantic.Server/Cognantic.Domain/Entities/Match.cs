using Cognantic.Domain.Common;

namespace Cognantic.Domain.Entities;

public class Match : BaseEntity
{
    public Guid PatientId { get; set; }
    public virtual Patient Patient { get; set; } = null!;

    public Guid ClinicianId { get; set; }
    public virtual Clinician Clinician { get; set; } = null!;

    public double MatchScore { get; set; } // 0.0 to 1.0
    public string MatchReason { get; set; } = string.Empty;
    public bool IsAccepted { get; set; } = false;
    public string Status { get; set; }
    public DateTime UpdatedTime { get; set; }
}