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

        // Company profile columns (Database/Scripts/003_TmsErp.sql). LrTerms and InvoiceTerms are NVARCHAR(MAX).
        builder.Property(t => t.LegalName).HasMaxLength(200);
        builder.Property(t => t.Website).HasMaxLength(200);
        builder.Property(t => t.Cin).HasMaxLength(30);
        builder.Property(t => t.TransporterId).HasMaxLength(30);
        builder.Property(t => t.BankName).HasMaxLength(100);
        builder.Property(t => t.AccountName).HasMaxLength(200);
        builder.Property(t => t.AccountNo).HasMaxLength(30);
        builder.Property(t => t.Ifsc).HasMaxLength(15);
        builder.Property(t => t.BankBranch).HasMaxLength(100);
        builder.Property(t => t.GstMechanism).HasMaxLength(20);
        builder.Property(t => t.LrPrefix).HasMaxLength(10);
        builder.Property(t => t.TripPrefix).HasMaxLength(10);
        builder.Property(t => t.InvoicePrefix).HasMaxLength(10);

        builder.HasIndex(t => t.Code).IsUnique();
    }
}

public class BranchMasterConfiguration : IEntityTypeConfiguration<BranchMaster>
{
    public void Configure(EntityTypeBuilder<BranchMaster> builder)
    {
        builder.ToTable("BranchMaster");
        builder.HasKey(b => b.BranchId);

        builder.Property(b => b.PublicId).HasMaxLength(50).IsRequired();
        builder.Property(b => b.BranchName).HasMaxLength(150).IsRequired();
        builder.Property(b => b.BranchCode).HasMaxLength(20).IsRequired();
        builder.Property(b => b.BranchType).HasMaxLength(50);
        builder.Property(b => b.BranchEmail).HasMaxLength(256);
        builder.Property(b => b.BranchPhone).HasMaxLength(20);
        builder.Property(b => b.BranchAddress).HasMaxLength(500);
        builder.Property(b => b.BranchCity).HasMaxLength(100);
        builder.Property(b => b.BranchState).HasMaxLength(100);
        builder.Property(b => b.BranchPincode).HasMaxLength(10);
        builder.Property(b => b.Gstin).HasMaxLength(15);
        builder.Property(b => b.Manager).HasMaxLength(150);

        // The same branch code may be reused by different companies, but not inside one.
        builder.HasIndex(b => new { b.TenantId, b.BranchCode }).IsUnique();

        // The id the UI knows the branch by.
        builder.HasIndex(b => new { b.TenantId, b.PublicId }).IsUnique();
    }
}

public class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.Property(u => u.FullName).IsRequired();
        builder.Property(u => u.RoleName).HasMaxLength(200);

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
        // Same ids as Database/Scripts/001_AddTenancy.sql and 003_TmsErp.sql, which are what actually insert these rows.
        builder.HasData(
            Role("6f1c2f0e-6c1b-4d57-9c0a-2f0b8f6f1a01", AppRoles.TenantAdmin),
            Role("6f1c2f0e-6c1b-4d57-9c0a-2f0b8f6f1a02", AppRoles.User),
            Role("6f1c2f0e-6c1b-4d57-9c0a-2f0b8f6f1a03", AppRoles.Dispatcher),
            Role("6f1c2f0e-6c1b-4d57-9c0a-2f0b8f6f1a04", AppRoles.Accountant),
            Role("6f1c2f0e-6c1b-4d57-9c0a-2f0b8f6f1a05", AppRoles.Driver));
    }

    private static IdentityRole Role(string id, string name) =>
        new() { Id = id, Name = name, NormalizedName = name.ToUpperInvariant(), ConcurrencyStamp = id };
}
