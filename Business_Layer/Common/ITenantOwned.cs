namespace Business_Layer.Common;

/// <summary>
/// Marks an entity whose rows belong to exactly one company (tenant).
/// AppDbContext automatically filters every query on these entities by the
/// logged-in company and stamps TenantId on insert, so new TMS entities
/// (Vehicle, Driver, Trip, ...) only need to implement this interface.
/// </summary>
public interface ITenantOwned
{
    int TenantId { get; set; }
}
