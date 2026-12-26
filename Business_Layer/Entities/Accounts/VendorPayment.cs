using Business_Layer.Common;

namespace Business_Layer.Accounts;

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
