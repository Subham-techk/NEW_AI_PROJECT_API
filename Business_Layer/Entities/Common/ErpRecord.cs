using System.Text.Json.Serialization;

namespace Business_Layer.Common;

/// <summary>
/// Base of every TMS data record (customer, vehicle, LR, trip, invoice ...).
/// The classes mirror the TypeScript interfaces of TMS_UI (src/app/core/erp/erp.models.ts) property for
/// property, so a record is stored and sent back exactly as the UI sent it.
/// <para>
/// <see cref="Id"/> is made by the UI (e.g. "CUS-my4ahx4mti130"); other records refer to it, so the server
/// never replaces it. The primary key is (TenantId, Id).
/// </para>
/// </summary>
public abstract class ErpRecord : ITenantOwned
{
    /// <summary>Company of the record. Always taken from the token, never read from or written to JSON.</summary>
    [JsonIgnore]
    public int TenantId { get; set; }

    [JsonPropertyOrder(-1)]
    public string Id { get; set; } = "";
}
