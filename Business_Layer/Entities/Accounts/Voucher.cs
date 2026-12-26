using Business_Layer.Common;

namespace Business_Layer.Accounts;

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
