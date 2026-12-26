using Business_Layer.Tenancy;

namespace Application_Layer.Company;

/// <summary>Database work for the caller's own company row (table Tenants).</summary>
public interface ICompanyRepository
{
    /// <summary>The company of the logged-in user, for reading only.</summary>
    Task<Tenant?> GetAsync(CancellationToken ct = default);

    /// <summary>The company of the logged-in user, tracked so that changes can be saved.</summary>
    Task<Tenant?> GetForUpdateAsync(CancellationToken ct = default);

    Task SaveChangesAsync(CancellationToken ct = default);
}

/// <summary>Database work for the alerts a user has marked as read.</summary>
public interface IAlertRepository
{
    Task<List<string>> GetReadAsync(string userId, CancellationToken ct = default);

    /// <summary>Replaces the user's whole list and returns what is stored now.</summary>
    Task<List<string>> ReplaceReadAsync(int tenantId, string userId, IReadOnlyCollection<string> alertIds, CancellationToken ct = default);
}
