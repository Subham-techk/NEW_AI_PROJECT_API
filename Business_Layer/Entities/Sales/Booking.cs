using Business_Layer.Common;

namespace Business_Layer.Sales;

public class Booking : ErpRecord
{
    public string BookingNo { get; set; } = "";
    public DateOnly? Date { get; set; }
    public string BranchId { get; set; } = "";
    public string CustomerId { get; set; } = "";
    public string ConsignorId { get; set; } = "";
    public string ConsigneeId { get; set; } = "";
    public string From { get; set; } = "";
    public string To { get; set; } = "";
    public string PickupAddress { get; set; } = "";
    public string DeliveryAddress { get; set; } = "";
    public DateOnly? PickupDate { get; set; }
    public DateOnly? DeliveryDate { get; set; }
    public string VehicleType { get; set; } = "";
    public string Material { get; set; } = "";
    public int Packages { get; set; }
    public decimal WeightTon { get; set; }
    public string Basis { get; set; } = "";
    public decimal Rate { get; set; }
    public decimal Freight { get; set; }
    public string FreightTerms { get; set; } = "";
    public string CustomerRef { get; set; } = "";
    public string QuotationId { get; set; } = "";
    public string Status { get; set; } = "";
    public string Remarks { get; set; } = "";
}
