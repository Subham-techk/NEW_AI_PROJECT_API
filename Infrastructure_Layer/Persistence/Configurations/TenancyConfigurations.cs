using Application_Layer.Common;
using Business_Layer.Tenancy;
using Infrastructure_Layer.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure_Layer.Persistence.Configurations;

public class TenantConfiguration : IEntityTypeConfiguration<Tenant>
{
    public void Configure(EntityTypeBuilder<Tenant> builder)
    {
        builder.ToTable("Tenants");
        builder.HasKey(t => t.TenantId);

        builder.Property(t => t.Name).HasMaxLength(200).IsRequired();
        builder.Property(t => t.Code).HasMaxLength(20).IsRequired();
        builder.Property(t => t.Email).HasMaxLength(256);
        builder.Property(t => t.Phone).HasMaxLength(20);
        builder.Property(t => t.Address).HasMaxLength(500);
        builder.Property(t => t.BusinessType).HasMaxLength(50);
        builder.Property(t => t.GstNumber).HasMaxLength(15);
        builder.Property(t => t.PanNumber).HasMaxLength(10);
        builder.Property(t => t.Country).HasMaxLength(100);
        builder.Property(t => t.State).HasMaxLength(100);
        builder.Property(t => t.City).HasMaxLength(100);
        builder.Property(t => t.Pincode).HasMaxLength(10);

        builder.HasIndex(t => t.Code).IsUnique();
    }
}

public class BranchMasterConfiguration : IEntityTypeConfiguration<BranchMaster>
{
    public void Configure(EntityTypeBuilder<BranchMaster> builder)
    {
        builder.ToTable("BranchMaster");
        builder.HasKey(b => b.BranchId);

        builder.Property(b => b.BranchName).HasMaxLength(150).IsRequired();
        builder.Property(b => b.BranchCode).HasMaxLength(20).IsRequired();
        builder.Property(b => b.BranchEmail).HasMaxLength(256);
        builder.Property(b => b.BranchPhone).HasMaxLength(20);
        builder.Property(b => b.BranchAddress).HasMaxLength(500);
        builder.Property(b => b.BranchCity).HasMaxLength(100);
        builder.Property(b => b.BranchState).HasMaxLength(100);
        builder.Property(b => b.BranchPincode).HasMaxLength(10);

        // The same branch code may be reused by different companies, but not inside one.
        builder.HasIndex(b => new { b.TenantId, b.BranchCode }).IsUnique();
    }
}

public class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.Property(u => u.FullName).IsRequired();

        builder.HasIndex(u => u.TenantId);

        builder.HasOne<Tenant>()
            .WithMany()
            .HasForeignKey(u => u.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<BranchMaster>()
            .WithMany()
            .HasForeignKey(u => u.BranchId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class RoleConfiguration : IEntityTypeConfiguration<IdentityRole>
{
    public void Configure(EntityTypeBuilder<IdentityRole> builder)
    {
        // Same ids as Database/Scripts/001_AddTenancy.sql, which is what actually inserts these rows.
        builder.HasData(
            new IdentityRole
            {
                Id = "6f1c2f0e-6c1b-4d57-9c0a-2f0b8f6f1a01",
                Name = AppRoles.TenantAdmin,
                NormalizedName = AppRoles.TenantAdmin.ToUpperInvariant(),
                ConcurrencyStamp = "6f1c2f0e-6c1b-4d57-9c0a-2f0b8f6f1a01"
            },
            new IdentityRole
            {
                Id = "6f1c2f0e-6c1b-4d57-9c0a-2f0b8f6f1a02",
                Name = AppRoles.User,
                NormalizedName = AppRoles.User.ToUpperInvariant(),
                ConcurrencyStamp = "6f1c2f0e-6c1b-4d57-9c0a-2f0b8f6f1a02"
            });
    }
}
