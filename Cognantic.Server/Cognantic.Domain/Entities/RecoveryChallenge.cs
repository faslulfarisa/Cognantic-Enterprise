using Cognantic.Domain.Common;

namespace Cognantic.Domain.Entities;

public enum RecoveryPurpose
{
    Unknown = 0,
    PasswordReset = 1,
    AccountEnrollment = 2,
    LegacyActivation = 3
}

public class RecoveryChallenge : BaseEntity
{
    public Guid IdentityUserId { get; set; }

    public Guid? LegacyIdentityMappingId { get; set; }

    public RecoveryPurpose Purpose { get; set; }

    public byte[] TokenDigest { get; set; } = Array.Empty<byte>();

    public DateTimeOffset IssuedAtUtc { get; set; }

    public DateTimeOffset ExpiresAtUtc { get; set; }

    public DateTimeOffset? ConsumedAtUtc { get; set; }

    public DateTimeOffset? RevokedAtUtc { get; set; }

    public int FailedAttempts { get; set; }

    public int AttemptLimit { get; set; }
}