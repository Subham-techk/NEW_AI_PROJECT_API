using Business_Layer.Common;

namespace Business_Layer.Sales;

public class Quotation : ErpRecord
{
    public string QuoteNo { get; set; } = "";
    public DateOnly? Date { get; set; }
    public DateOnly? ValidTill { get; set; }
    public string CustomerId { get; set; } = "";
    public string From { get; set; } = "";
    public string To { get; set; } = "";
    public string VehicleType { get; set; } = "";
    public string Material { get; set; } = "";
    public decimal WeightTon { get; set; }
    public string Basis { get; set; } = "";
    public decimal Rate { get; set; }
    public decimal OtherCharges { get; set; }
    public string Status { get; set; } = "";
    public string Remarks { get; set; } = "";
}
