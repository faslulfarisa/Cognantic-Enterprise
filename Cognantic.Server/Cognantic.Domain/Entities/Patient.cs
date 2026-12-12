using Cognantic.Domain.Common;

namespace Cognantic.Domain.Entities;

public class Patient : BaseEntity
{
    // ── Identity link ─────────────────────────────────────────────
    public string Name { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public virtual User User { get; set; } = null!;
    public string Email { get; set; } = string.Empty;

    // ── Clinical data ─────────────────────────────────────────────
    public string MRNo { get; set; } = string.Empty;
    public string Narrative { get; set; } = string.Empty;
    public int ResilienceScore { get; set; }
    public string CurrentStep { get; set; } = "Step 1 of 12";

    // ── Intake Step 1 fields (NEW) ────────────────────────────────
    public string Language { get; set; } = string.Empty;   // "English", "Malayalam" …
    public string AgeGroup { get; set; } = string.Empty;   // "26 – 40" …
    public string Location { get; set; } = string.Empty;   // "Kochi, Kerala"
    public string SessionMode { get; set; } = string.Empty;   // "video" | "voice" | "chat"

    // ── Relationships ─────────────────────────────────────────────
    public virtual ICollection<Match> Matches { get; set; } = new HashSet<Match>();
    public virtual ICollection<Session> Sessions { get; set; } = new HashSet<Session>();
}