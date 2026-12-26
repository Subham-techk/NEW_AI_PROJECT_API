using Business_Layer.Common;

namespace Business_Layer.Security;

/// <summary>
/// A role the company created, or its own version of a standard role (same name, e.g. "Dispatcher").
/// The UI's <c>Role</c>. Users carry the role by <see cref="Name"/>.
/// </summary>
public class TenantRole : ErpRecord
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";

    /// <summary>Menu routes the role may open, e.g. "/sales/bookings".</summary>
    public List<string> Permissions { get; set; } = new();
    public string Status { get; set; } = "";
}
