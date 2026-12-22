using Cognantic.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cognantic.Infrastructure.Persistence;

public class OrganizationConfiguration
    : IEntityTypeConfiguration<Organization>
{
    public void Configure(EntityTypeBuilder<Organization> builder)
    {
        builder.ToTable("Organizations", "Cognantic");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(x => x.RowVersion)
            .IsRowVersion();
    }
}

public class BranchConfiguration
    : IEntityTypeConfiguration<Branch>
{
    public void Configure(EntityTypeBuilder<Branch> builder)
    {
        builder.ToTable("Branches", "Cognantic");

        builder.HasKey(x => x.Id);

        builder.HasAlternateKey(x => new
        {
            x.OrganizationId,
            x.Id
        });

        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(x => x.RowVersion)
            .IsRowVersion();

        builder.HasOne<Organization>()
            .WithMany()
            .HasForeignKey(x => x.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class DepartmentConfiguration
    : IEntityTypeConfiguration<Department>
{
    public void Configure(EntityTypeBuilder<Department> builder)
    {
        builder.ToTable("Departments", "Cognantic");

        builder.HasKey(x => x.Id);

        builder.HasAlternateKey(x => new
        {
            x.OrganizationId,
            x.BranchId,
            x.Id
        });

        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(x => x.RowVersion)
            .IsRowVersion();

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

public class ClinicServiceConfiguration
    : IEntityTypeConfiguration<ClinicService>
{
    public void Configure(EntityTypeBuilder<ClinicService> builder)
    {
        builder.ToTable("ClinicServices", "Cognantic");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(x => x.RowVersion)
            .IsRowVersion();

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

        builder.HasOne<Department>()
            .WithMany()
            .HasForeignKey(x => new
            {
                x.OrganizationId,
                x.BranchId,
                x.DepartmentId
            })
            .HasPrincipalKey(x => new
            {
                x.OrganizationId,
                x.BranchId,
                x.Id
            })
            .OnDelete(DeleteBehavior.Restrict);
    }
}