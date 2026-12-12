using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Cognantic.Domain.Entities;

namespace Cognantic.Infrastucture.Persistence;

// 1. ADD THIS: Clinician Configuration
public class ClinicianConfiguration : IEntityTypeConfiguration<Clinician>
{
    public void Configure(EntityTypeBuilder<Clinician> builder)
    {
        builder.ToTable("Clinician", "Cognantic");
        builder.HasKey(x => x.Id);

        // Fix for HourlyRate warning
        builder.Property(x => x.HourlyRate).HasColumnType("decimal(18,2)");
        builder.Property(x => x.AvatarUrl)
    .HasDefaultValue("/images/default-avatar.png");
    }
}

// 2. KEEP THIS: Existing Session Configuration
public class SessionConfiguration : IEntityTypeConfiguration<Session>
{
    public void Configure(EntityTypeBuilder<Session> builder)
    {
        builder.ToTable("Session", "Cognantic");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Amount).HasColumnType("decimal(18,2)");

        builder.HasOne(x => x.Patient)
               .WithMany(p => p.Sessions)
               .HasForeignKey(x => x.PatientId);

        builder.HasOne(x => x.Clinician)
               .WithMany(c => c.Sessions)
               .HasForeignKey(x => x.ClinicianId);
    }
}

// 3. ADD THIS: SystemAnalytics Configuration
public class SystemAnalyticsConfiguration : IEntityTypeConfiguration<SystemAnalytics>
{
    public void Configure(EntityTypeBuilder<SystemAnalytics> builder)
    {
        builder.ToTable("SystemAnalytics", "Cognantic");
        builder.HasKey(x => x.Id);

        // Fix for GrossRevenue and PlatformNet warnings
        builder.Property(x => x.GrossRevenue).HasColumnType("decimal(18,2)");
        builder.Property(x => x.PlatformNet).HasColumnType("decimal(18,2)");
    }
}
public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users", "Cognantic");
        builder.HasKey(x => x.Id);

        // This is the critical fix for the NULL insert error:
        builder.Property(x => x.RowVersion)
            .IsRowVersion()               // Tells EF it's a SQL 'rowversion' type
            .IsConcurrencyToken()         // Uses it for optimistic locking
            .ValueGeneratedOnAddOrUpdate(); // Tells EF NOT to include it in INSERT/UPDATE statements

        builder.Property(x => x.Email).IsRequired().HasMaxLength(255);
        builder.HasIndex(x => x.Email).IsUnique();
    }
    public class PatientConfiguration : IEntityTypeConfiguration<Patient>
    {
        public void Configure(EntityTypeBuilder<Patient> builder)
        {
            builder.ToTable("Patients", "Cognantic");
            builder.HasKey(x => x.Id);

            builder.Property(x => x.MRNo).HasMaxLength(50).IsRequired();
            builder.Property(x => x.Narrative).IsRequired();
            builder.Property(x => x.RowVersion).IsRowVersion();

            // One-to-One relationship: One User has One Patient profile
            builder.HasOne(x => x.User)
                   .WithOne()
                   .HasForeignKey<Patient>(x => x.UserId)
                   .OnDelete(DeleteBehavior.Cascade);
        }
    }

    public class MatchConfiguration : IEntityTypeConfiguration<Match>
    {
        public void Configure(EntityTypeBuilder<Match> builder)
        {
            builder.ToTable("Match", "Cognantic");
            builder.HasKey(x => x.Id);

            builder.Property(x => x.RowVersion).IsRowVersion();

            builder.HasOne(x => x.Patient)
                   .WithMany(p => p.Matches)
                   .HasForeignKey(x => x.PatientId);

            builder.HasOne(x => x.Clinician)
                   .WithMany(c => c.Matches)
                   .HasForeignKey(x => x.ClinicianId);
        }
    }
}


