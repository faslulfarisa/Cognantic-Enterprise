using Cognantic.Domain.Common;

namespace Cognantic.Domain.Entities;

public enum LegacyIdentityStatus
{
    PendingVerification = 0,
    Verified = 1,
    NeedsReview = 2
}

public class LegacyIdentityMapping : BaseEntity
{
    public Guid LegacyUserId { get; set; }

    public Guid? IdentityUserId { get; set; }

    public Guid? LegacyPatientId { get; set; }

    public Guid? LegacyClinicianId { get; set; }

    public LegacyIdentityStatus Status { get; set; }
        = LegacyIdentityStatus.PendingVerification;

    public DateTimeOffset? VerifiedAtUtc { get; set; }
}