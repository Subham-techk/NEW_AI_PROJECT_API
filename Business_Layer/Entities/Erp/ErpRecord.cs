using System.Text.Json.Serialization;
using Business_Layer.Common;

namespace Business_Layer.Erp;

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

// ---- Parts of a record. Stored with their parent in a JSON column, returned with it. ----

public class Contact
{
    public string Name { get; set; } = "";
    public string Role { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Email { get; set; } = "";
}

public class SiteAddress
{
    public string Label { get; set; } = "";
    public string Type { get; set; } = "";
    public string Address { get; set; } = "";
    public string City { get; set; } = "";
    public string State { get; set; } = "";
    public string Pincode { get; set; } = "";
    public string Gstin { get; set; } = "";
}

public class DocumentRef
{
    public string Type { get; set; } = "";
    public string Number { get; set; } = "";
    public string Expiry { get; set; } = "";
    public string FileName { get; set; } = "";
}

public class LrItem
{
    public string Description { get; set; } = "";
    public string Packing { get; set; } = "";
    public decimal Packages { get; set; }
    public decimal ActualKg { get; set; }
    public decimal ChargedKg { get; set; }
}

public class Pod
{
    public string Date { get; set; } = "";
    public string ReceivedBy { get; set; } = "";
    public string Condition { get; set; } = "";
    public decimal ShortagePkgs { get; set; }
    public decimal ClaimAmount { get; set; }
    public string FileName { get; set; } = "";
    public string Remarks { get; set; } = "";
}

public class TripAdvance
{
    public string Date { get; set; } = "";
    public decimal Amount { get; set; }
    public string Mode { get; set; } = "";
    public string Remarks { get; set; } = "";
}

public class TripExpense
{
    public string Date { get; set; } = "";
    public string Head { get; set; } = "";
    public decimal Amount { get; set; }
    public string PaidBy { get; set; } = "";
    public string Remarks { get; set; } = "";
}

public class TripEvent
{
    public string At { get; set; } = "";
    public string Status { get; set; } = "";
    public string Location { get; set; } = "";
    public string Note { get; set; } = "";
}

public class InvoiceLine
{
    public string LrId { get; set; } = "";
    public string LrNo { get; set; } = "";
    public string Date { get; set; } = "";
    public string From { get; set; } = "";
    public string To { get; set; } = "";
    public string VehicleNo { get; set; } = "";
    public decimal Amount { get; set; }
}

public class ReceiptAllocation
{
    public string InvoiceId { get; set; } = "";
    public decimal Amount { get; set; }
    public decimal Tds { get; set; }
}
