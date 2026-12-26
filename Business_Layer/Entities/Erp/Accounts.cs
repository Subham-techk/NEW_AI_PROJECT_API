namespace Business_Layer.Erp;

public class FreightInvoice : ErpRecord
{
    public string InvoiceNo { get; set; } = "";
    public DateOnly? Date { get; set; }
    public DateOnly? DueDate { get; set; }
    public string CustomerId { get; set; } = "";
    public string BranchId { get; set; } = "";
    public List<InvoiceLine> Lines { get; set; } = new();
    public decimal Taxable { get; set; }
    public string GstMechanism { get; set; } = "";
    public decimal GstPct { get; set; }
    public decimal Cgst { get; set; }
    public decimal Sgst { get; set; }
    public decimal Igst { get; set; }
    public decimal Total { get; set; }
    public string Remarks { get; set; } = "";
    public bool Cancelled { get; set; }
}

public class Receipt : ErpRecord
{
    public string ReceiptNo { get; set; } = "";
    public DateOnly? Date { get; set; }
    public string CustomerId { get; set; } = "";
    public string Mode { get; set; } = "";
    public string RefNo { get; set; } = "";
    public List<ReceiptAllocation> Allocations { get; set; } = new();
    public string Remarks { get; set; } = "";
}

public class VendorPayment : ErpRecord
{
    public string PaymentNo { get; set; } = "";
    public DateOnly? Date { get; set; }
    public string VendorId { get; set; } = "";
    public string TripId { get; set; } = "";
    public decimal Amount { get; set; }
    public decimal Tds { get; set; }
    public string Mode { get; set; } = "";
    public string RefNo { get; set; } = "";
}

public class Settlement : ErpRecord
{
    public string SettlementNo { get; set; } = "";
    public DateOnly? Date { get; set; }
    public string TripId { get; set; } = "";
    public string DriverId { get; set; } = "";
    public decimal Advance { get; set; }
    public decimal Expenses { get; set; }

    /// <summary>Advance minus expenses. Positive: driver returns cash. Negative: company pays the driver.</summary>
    public decimal Balance { get; set; }
    public string Mode { get; set; } = "";
    public string Remarks { get; set; } = "";
}

public class Voucher : ErpRecord
{
    public string VoucherNo { get; set; } = "";
    public DateOnly? Date { get; set; }
    public string Type { get; set; } = "";
    public string Head { get; set; } = "";
    public decimal Amount { get; set; }
    public string Mode { get; set; } = "";
    public string Party { get; set; } = "";
    public string VehicleId { get; set; } = "";
    public string RefNo { get; set; } = "";
    public string Remarks { get; set; } = "";
}
