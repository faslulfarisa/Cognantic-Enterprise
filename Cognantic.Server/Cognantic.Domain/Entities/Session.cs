using Cognantic.Domain.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cognantic.Domain.Entities;

public class Session : BaseEntity
{
    public Guid PatientId { get; set; }
    public virtual Patient Patient { get; set; } = null!;

    public Guid ClinicianId { get; set; }
    public virtual Clinician Clinician { get; set; } = null!;

    public DateTime SessionDate { get; set; }
    public int ModuleStep { get; set; } // The 12-step roadmap tracker
    public string SessionType { get; set; } = "CBT Session";
    public string Status { get; set; } = "Scheduled";
    public decimal Amount { get; set; }
    public string Notes { get; set; }
    public string? MeetLink { get; set; }
    public string? ConfirmationCode { get; set; }
    public DateTime? ActualStartTime { get; set; }
    public DateTime? ActualEndTime { get; set; }
    public int OvertimeMinutes { get; set; } = 0;
    public decimal OvertimeCharged { get; set; } = 0m;
    public DateTime? LinkSentAt { get; set; }
    public string SessionId { get; set; }

}