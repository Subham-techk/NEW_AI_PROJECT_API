using Business_Layer.Common;

namespace Business_Layer.Tenancy;

/// <summary>One alert a user has marked as read. The alerts themselves are worked out by the UI.</summary>
public class AlertRead : ITenantOwned
{
    public int TenantId { get; set; }

    public string UserId { get; set; } = string.Empty;

    public string AlertId { get; set; } = string.Empty;
}
