namespace Business_Layer.Common;

// Small pieces that live inside a record (stored as JSON in one column of the parent row).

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
