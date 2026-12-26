using Business_Layer.Common;

namespace Business_Layer.Accounts;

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
