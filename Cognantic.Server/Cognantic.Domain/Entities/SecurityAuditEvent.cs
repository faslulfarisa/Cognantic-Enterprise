namespace Cognantic.Domain.Entities;

public enum AuditOutcome
{
    Unknown = 0,
    Succeeded = 1,
    Denied = 2,
    Failed = 3
}

public class SecurityAuditEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public DateTimeOffset OccurredAtUtc { get; set; }

    public Guid? ActorIdentityUserId { get; set; }

    public Guid? OrganizationId { get; set; }

    public Guid? BranchId { get; set; }

    public string Action { get; set; } = string.Empty;

    public string ResourceType { get; set; } = string.Empty;

    public Guid? ResourceId { get; set; }

    public AuditOutcome Outcome { get; set; }

    public byte[]? ResourceVersion { get; set; }

    public string CorrelationId { get; set; } = string.Empty;
}