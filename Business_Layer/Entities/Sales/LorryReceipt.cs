using Business_Layer.Common;

namespace Business_Layer.Sales;

public class LorryReceipt : ErpRecord
{
    public string LrNo { get; set; } = "";
    public DateOnly? Date { get; set; }
    public string BranchId { get; set; } = "";
    public string BookingId { get; set; } = "";
    public string CustomerId { get; set; } = "";
    public string ConsignorId { get; set; } = "";
    public string ConsigneeId { get; set; } = "";
    public string From { get; set; } = "";
    public string To { get; set; } = "";
    public string PickupAddress { get; set; } = "";
    public string DeliveryAddress { get; set; } = "";
    public string FreightTerms { get; set; } = "";
    public string DeliveryType { get; set; } = "";
    public string RiskType { get; set; } = "";
    public List<LrItem> Items { get; set; } = new();
    public string InvoiceNo { get; set; } = "";
    public DateOnly? InvoiceDate { get; set; }
    public decimal InvoiceValue { get; set; }
    public string EwayBill { get; set; } = "";
    public DateOnly? EwayExpiry { get; set; }
    public decimal Freight { get; set; }
    public decimal Loading { get; set; }
    public decimal Unloading { get; set; }
    public decimal Detention { get; set; }
    public decimal Docket { get; set; }
    public string TripId { get; set; } = "";
    public string BillId { get; set; } = "";
    public Pod? Pod { get; set; }
    public string Status { get; set; } = "";
    public string Remarks { get; set; } = "";
}
