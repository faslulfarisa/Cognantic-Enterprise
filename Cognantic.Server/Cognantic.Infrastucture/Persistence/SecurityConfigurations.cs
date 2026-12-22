using Cognantic.Domain.Entities;
using Cognantic.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cognantic.Infrastructure.Persistence;

public class AuthSessionConfiguration
    : IEntityTypeConfiguration<AuthSession>
{
    public void Configure(EntityTypeBuilder<AuthSession> builder)
    {
        builder.ToTable("AuthSessions", "Cognantic", table =>
        {
            table.HasCheckConstraint(
                "CK_AuthSession_Expiry",
                "[ExpiresAtUtc] > [IssuedAtUtc]");

            table.HasCheckConstraint(
                "CK_AuthSession_Revocation",
                "[RevokedAtUtc] IS NULL OR " +
                "[RevokedAtUtc] >= [IssuedAtUtc]");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.RowVersion)
            .IsRowVersion();

        builder.HasIndex(x => new
        {
            x.IdentityUserId,
            x.RevokedAtUtc,
            x.ExpiresAtUtc
        });

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(x => x.IdentityUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
public class RecoveryChallengeConfiguration
    : IEntityTypeConfiguration<RecoveryChallenge>
{
    public void Configure(
        EntityTypeBuilder<RecoveryChallenge> builder)
    {
        builder.ToTable("RecoveryChallenges", "Cognantic", table =>
        {
            table.HasCheckConstraint(
                "CK_RecoveryChallenge_Expiry",
                "[ExpiresAtUtc] > [IssuedAtUtc]");

            table.HasCheckConstraint(
                "CK_RecoveryChallenge_Attempts",
                "[AttemptLimit] > 0 AND " +
                "[FailedAttempts] >= 0 AND " +
                "[FailedAttempts] <= [AttemptLimit]");

            table.HasCheckConstraint(
                "CK_RecoveryChallenge_Purpose",
                "([Purpose] IN (1, 2) AND " +
                "[LegacyIdentityMappingId] IS NULL) OR " +
                "([Purpose] = 3 AND " +
                "[LegacyIdentityMappingId] IS NOT NULL)");

            table.HasCheckConstraint(
                "CK_RecoveryChallenge_Digest",
                "DATALENGTH([TokenDigest]) = 32");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.TokenDigest)
            .IsRequired()
            .HasColumnType("varbinary(32)");

        builder.Property(x => x.RowVersion)
            .IsRowVersion();

        builder.HasIndex(x => new
        {
            x.IdentityUserId,
            x.Purpose
        });

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(x => x.IdentityUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<LegacyIdentityMapping>()
            .WithMany()
            .HasForeignKey(x => x.LegacyIdentityMappingId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
public class SecurityAuditEventConfiguration
    : IEntityTypeConfiguration<SecurityAuditEvent>
{
    public void Configure(
        EntityTypeBuilder<SecurityAuditEvent> builder)
    {
        builder.ToTable("SecurityAuditEvents", "Cognantic", table =>
        {
            table.HasCheckConstraint(
                "CK_SecurityAuditEvent_Outcome",
                "[Outcome] IN (1, 2, 3)");

            table.HasCheckConstraint(
                "CK_SecurityAuditEvent_Scope",
                "[BranchId] IS NULL OR " +
                "[OrganizationId] IS NOT NULL");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Action)
            .IsRequired()
            .HasMaxLength(64);

        builder.Property(x => x.ResourceType)
            .IsRequired()
            .HasMaxLength(64);

        builder.Property(x => x.CorrelationId)
            .IsRequired()
            .HasMaxLength(128);

        builder.Property(x => x.ResourceVersion)
            .HasMaxLength(8);

        builder.HasIndex(x => x.OccurredAtUtc);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(x => x.ActorIdentityUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Organization>()
            .WithMany()
            .HasForeignKey(x => x.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Branch>()
            .WithMany()
            .HasForeignKey(x => new
            {
                x.OrganizationId,
                x.BranchId
            })
            .HasPrincipalKey(x => new
            {
                x.OrganizationId,
                x.Id
            })
            .OnDelete(DeleteBehavior.Restrict);
    }
}