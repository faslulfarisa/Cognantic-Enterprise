using Cognantic.Domain.Entities;
using Cognantic.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cognantic.Infrastructure.Persistence;

public class ApplicationUserConfiguration
    : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.ToTable("AspNetUsers", "Cognantic");

        builder.Property(x => x.FullName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.Email)
            .IsRequired()
            .HasMaxLength(256);

        builder.Property(x => x.NormalizedEmail)
            .IsRequired()
            .HasMaxLength(256);

        builder.HasIndex(x => x.NormalizedEmail)
            .IsUnique();

        builder.Property(x => x.UserName)
            .IsRequired();

        builder.Property(x => x.NormalizedUserName)
            .IsRequired();
    }
}

public class LegacyIdentityMappingConfiguration

    : IEntityTypeConfiguration<LegacyIdentityMapping>
{
    public void Configure(
        EntityTypeBuilder<LegacyIdentityMapping> builder)
    {
        builder.ToTable("LegacyIdentityMappings", "Cognantic", table =>
        {
            table.HasCheckConstraint(
                "CK_LegacyIdentity_Status",
                "[Status] IN (0, 1, 2)");

            table.HasCheckConstraint(
                "CK_LegacyIdentity_Verification",
                "[Status] <> 1 OR " +
                "([IdentityUserId] IS NOT NULL " +
                "AND [VerifiedAtUtc] IS NOT NULL)");
        });

        builder.HasKey(x => x.Id);

        builder.HasIndex(x => x.LegacyUserId)
            .IsUnique();

        builder.HasIndex(x => x.IdentityUserId)
            .IsUnique()
            .HasFilter("[IdentityUserId] IS NOT NULL");

        builder.Property(x => x.RowVersion)
            .IsRowVersion();

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.LegacyUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(x => x.IdentityUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Patient>()
            .WithMany()
            .HasForeignKey(x => new
            {
                x.LegacyUserId,
                x.LegacyPatientId
            })
            .HasPrincipalKey(x => new
            {
                x.UserId,
                x.Id
            })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Clinician>()
            .WithMany()
            .HasForeignKey(x => new
            {
                x.LegacyUserId,
                x.LegacyClinicianId
            })
            .HasPrincipalKey(x => new
            {
                x.UserId,
                x.Id
            })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
public class StaffRoleGrantConfiguration
    : IEntityTypeConfiguration<StaffRoleGrant>
{
    public void Configure(EntityTypeBuilder<StaffRoleGrant> builder)
    {
        builder.ToTable("StaffRoleGrants", "Cognantic", table =>
        {
            table.HasCheckConstraint(
                "CK_StaffRoleGrant_Scope",
                "([Role] = 1 AND [BranchId] IS NULL) OR " +
                "([Role] IN (2, 3, 4) AND [BranchId] IS NOT NULL) OR " +
                "([Role] = 5)");

            table.HasCheckConstraint(
                "CK_StaffRoleGrant_Dates",
                "[EffectiveToUtc] IS NULL OR " +
                "[EffectiveToUtc] > [EffectiveFromUtc]");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.RowVersion)
            .IsRowVersion();

        builder.HasIndex(x => new
        {
            x.IdentityUserId,
            x.OrganizationId,
            x.BranchId,
            x.Role
        })
        .IsUnique()
        .HasFilter("[IsActive] = 1");

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(x => x.IdentityUserId)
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
public class ClinicianProfileConfiguration
    : IEntityTypeConfiguration<ClinicianProfile>
{
    public void Configure(EntityTypeBuilder<ClinicianProfile> builder)
    {
        builder.ToTable("ClinicianProfiles", "Cognantic");

        builder.HasKey(x => x.Id);

        builder.HasAlternateKey(x => new
        {
            x.OrganizationId,
            x.Id
        });

        builder.HasIndex(x => new
        {
            x.OrganizationId,
            x.IdentityUserId
        })
        .IsUnique();

        builder.Property(x => x.DisplayName)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(x => x.RowVersion)
            .IsRowVersion();

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(x => x.IdentityUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Organization>()
            .WithMany()
            .HasForeignKey(x => x.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
public class ClinicianAssignmentConfiguration
    : IEntityTypeConfiguration<ClinicianAssignment>
{
    public void Configure(
        EntityTypeBuilder<ClinicianAssignment> builder)
    {
        builder.ToTable("ClinicianAssignments", "Cognantic", table =>
        {
            table.HasCheckConstraint(
                "CK_ClinicianAssignment_Dates",
                "[EffectiveToUtc] IS NULL OR " +
                "[EffectiveToUtc] > [EffectiveFromUtc]");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.RowVersion)
            .IsRowVersion();

        builder.HasIndex(x => new
        {
            x.OrganizationId,
            x.ClinicianProfileId,
            x.BranchId
        })
        .IsUnique()
        .HasFilter("[IsActive] = 1");

        builder.HasOne<ClinicianProfile>()
            .WithMany()
            .HasForeignKey(x => new
            {
                x.OrganizationId,
                x.ClinicianProfileId
            })
            .HasPrincipalKey(x => new
            {
                x.OrganizationId,
                x.Id
            })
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
public class ClinicPatientIdentityConfiguration
    : IEntityTypeConfiguration<ClinicPatientIdentity>
{
    public void Configure(
        EntityTypeBuilder<ClinicPatientIdentity> builder)
    {
        builder.ToTable("ClinicPatientIdentities", "Cognantic");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.RowVersion)
            .IsRowVersion();

        builder.HasIndex(x => new
        {
            x.OrganizationId,
            x.IdentityUserId
        })
        .IsUnique();

        builder.HasIndex(x => x.LegacyPatientId)
            .IsUnique()
            .HasFilter("[LegacyPatientId] IS NOT NULL");

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(x => x.IdentityUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Organization>()
            .WithMany()
            .HasForeignKey(x => x.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Patient>()
            .WithMany()
            .HasForeignKey(x => x.LegacyPatientId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}