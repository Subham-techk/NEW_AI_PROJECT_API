using Application_Layer.Common;

namespace Application_Layer.Company;

/// <summary>Alerts the logged-in user has marked as read. Each user has their own list.</summary>
public class AlertService : IAlertService
{
    private const int MaxAlertIdLength = 200;

    private readonly IAlertRepository _alertRepository;
    private readonly ICurrentUser _currentUser;

    public AlertService(IAlertRepository alertRepository, ICurrentUser currentUser)
    {
        _alertRepository = alertRepository;
        _currentUser = currentUser;
    }

    public async Task<Result<List<string>>> GetReadAsync(CancellationToken ct = default)
    {
        if (_currentUser.UserId is not { } userId)
            return Result.Ok(new List<string>());

        var ids = await _alertRepository.GetReadAsync(userId, ct);

        return Result.Ok(ids);
    }

    /// <summary>The UI sends the full list every time, so the stored list is replaced by it.</summary>
    public async Task<Result<List<string>>> ReplaceReadAsync(IReadOnlyCollection<string> alertIds, CancellationToken ct = default)
    {
        if (_currentUser.TenantId is not int tenantId || _currentUser.UserId is not { } userId)
            return Result.Forbidden("No company on this login.");

        // Drop empty, over-long and repeated ids before they reach the database.
        var cleanIds = alertIds
            .Where(id => !string.IsNullOrWhiteSpace(id) && id.Length <= MaxAlertIdLength)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var saved = await _alertRepository.ReplaceReadAsync(tenantId, userId, cleanIds, ct);

        return Result.Ok(saved);
    }
}
