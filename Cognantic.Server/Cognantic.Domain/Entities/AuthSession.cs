using Cognantic.Domain.Common;

namespace Cognantic.Domain.Entities;

public class AuthSession : BaseEntity
{
    public Guid IdentityUserId { get; set; }

    public DateTimeOffset IssuedAtUtc { get; set; }

    public DateTimeOffset ExpiresAtUtc { get; set; }

    public DateTimeOffset? RevokedAtUtc { get; set; }
}