using Application_Layer.Common;
using Business_Layer.Common;
using Business_Layer.Tenancy;
using Infrastructure_Layer.Identity;
using Infrastructure_Layer.Persistence.Configurations;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure_Layer.Persistence;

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

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Rates per litre, weights in tons and mileage need more than two decimals.
        configurationBuilder.Properties<decimal>().HavePrecision(18, 4);
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // Customers, vehicles, LRs, trips, invoices ... (reached through Set<T>()).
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
