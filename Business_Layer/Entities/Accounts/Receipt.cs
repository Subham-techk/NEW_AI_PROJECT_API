using Business_Layer.Common;

namespace Business_Layer.Accounts;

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
