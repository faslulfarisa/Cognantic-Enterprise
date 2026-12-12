using Cognantic.Domain.Common;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using static System.Collections.Specialized.BitVector32;

namespace Cognantic.Domain.Entities;

public class Clinician : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Specialty { get; set; } = string.Empty;
    public string? Credential { get; set; } // e.g., MD, PhD
    public decimal? HourlyRate { get; set; }
    public string? AvatarUrl { get; set; }
    public string VettingStatus { get; set; } = "Pending";
    public string ExperienceInYears { get; set; }
    public virtual ICollection<Match> Matches { get; set; } = new HashSet<Match>();
    public virtual ICollection<Session> Sessions { get; set; } = new HashSet<Session>();
    public Guid UserId { get; set; }

}
