using Application_Layer.Common;
using Business_Layer.Common;
using Business_Layer.Accounts;
using Business_Layer.Dispatch;
using Business_Layer.Fleet;
using Business_Layer.Masters;
using Business_Layer.Sales;
using Business_Layer.Security;
using Business_Layer.Tenancy;
using Persistence_Layer.Identity;
using Persistence_Layer.Configurations;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Persistence_Layer;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    private readonly ICurrentUser _currentUser;

    public AppDbContext(DbContextOptions<AppDbContext> options, ICurrentUser currentUser) : base(options)
    {
        _currentUser = currentUser;
    }

    /// <summary>
    /// Company of the logged-in user. Null outside an authenticated request,
    /// in which case tenant-owned tables return no rows at all.
    /// </summary>
    public int? CurrentTenantId => _currentUser.TenantId;

    public DbSet<Tenant> Tenants => Set<Tenant>();

    public DbSet<BranchMaster> BranchMaster => Set<BranchMaster>();

    public DbSet<AlertRead> AlertReads => Set<AlertRead>();

    // ---- TMS data tables (configured in ErpConfigurations.cs) ----

    public DbSet<Customer> Customers => Set<Customer>();

    public DbSet<Vendor> Vendors => Set<Vendor>();

    public DbSet<Vehicle> Vehicles => Set<Vehicle>();

    public DbSet<Driver> Drivers => Set<Driver>();

    public DbSet<RouteMaster> Routes => Set<RouteMaster>();

    public DbSet<Material> Materials => Set<Material>();

    public DbSet<RateContract> RateContracts => Set<RateContract>();

    public DbSet<TenantRole> TenantRoles => Set<TenantRole>();

    public DbSet<Quotation> Quotations => Set<Quotation>();

    public DbSet<Booking> Bookings => Set<Booking>();

    public DbSet<LorryReceipt> LorryReceipts => Set<LorryReceipt>();

    public DbSet<Trip> Trips => Set<Trip>();

    public DbSet<FuelLog> FuelLogs => Set<FuelLog>();

    public DbSet<MaintenanceJob> MaintenanceJobs => Set<MaintenanceJob>();

    public DbSet<Tyre> Tyres => Set<Tyre>();

    public DbSet<FreightInvoice> Invoices => Set<FreightInvoice>();

    public DbSet<Receipt> Receipts => Set<Receipt>();

    public DbSet<VendorPayment> VendorPayments => Set<VendorPayment>();

    public DbSet<Settlement> Settlements => Set<Settlement>();

    public DbSet<Voucher> Vouchers => Set<Voucher>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Rates per litre, weights in tons and mileage need more than two decimals.
        configurationBuilder.Properties<decimal>().HavePrecision(18, 4);
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // Customers, vehicles, LRs, trips, invoices ....
        ErpModel.Configure(builder);

        // Every ITenantOwned entity gets "WHERE TenantId = <logged-in company>" on every query.
        foreach (var entityType in builder.Model.GetEntityTypes().ToList())
        {
            if (typeof(ITenantOwned).IsAssignableFrom(entityType.ClrType))
            {
                typeof(AppDbContext)
                    .GetMethod(nameof(ApplyTenantFilter), System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
                    .MakeGenericMethod(entityType.ClrType)
                    .Invoke(this, new object[] { builder });
            }
        }
    }

    private void ApplyTenantFilter<TEntity>(ModelBuilder builder) where TEntity : class, ITenantOwned
    {
        builder.Entity<TEntity>().HasQueryFilter(e => e.TenantId == CurrentTenantId);
        builder.Entity<TEntity>().HasIndex(e => e.TenantId);
        builder.Entity<TEntity>()
            .HasOne<Tenant>()
            .WithMany()
            .HasForeignKey(e => e.TenantId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        EnforceTenantOwnership();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        EnforceTenantOwnership();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    /// <summary>
    /// New tenant-owned rows are stamped with the caller's company, and a row can
    /// never be written into, or moved to, a different company.
    /// </summary>
    private void EnforceTenantOwnership()
    {
        foreach (var entry in ChangeTracker.Entries<ITenantOwned>())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted))
                continue;

            var tenantId = CurrentTenantId
                ?? throw new InvalidOperationException($"Cannot save {entry.Metadata.ClrType.Name} without a logged-in company.");

            if (entry.State == EntityState.Added)
            {
                entry.Entity.TenantId = tenantId;
            }
            else if (entry.Property(e => e.TenantId).OriginalValue != tenantId || entry.Entity.TenantId != tenantId)
            {
                throw new InvalidOperationException($"{entry.Metadata.ClrType.Name} belongs to a different company.");
            }
        }
    }
}
