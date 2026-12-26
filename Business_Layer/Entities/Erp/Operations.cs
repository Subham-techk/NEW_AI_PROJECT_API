namespace Business_Layer.Erp;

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

public class Trip : ErpRecord
{
    public string TripNo { get; set; } = "";
    public DateOnly? Date { get; set; }
    public string BranchId { get; set; } = "";
    public List<string> LrIds { get; set; } = new();
    public string VehicleMode { get; set; } = "";
    public string VehicleId { get; set; } = "";
    public string VehicleNo { get; set; } = "";
    public string VendorId { get; set; } = "";
    public string DriverId { get; set; } = "";
    public string DriverName { get; set; } = "";
    public string DriverPhone { get; set; } = "";
    public string From { get; set; } = "";
    public string To { get; set; } = "";
    public decimal DistanceKm { get; set; }
    public decimal StartKm { get; set; }
    public decimal EndKm { get; set; }
    public DateOnly? EtaDate { get; set; }
    public decimal HireAmount { get; set; }
    public List<TripAdvance> Advances { get; set; } = new();
    public List<TripExpense> Expenses { get; set; } = new();
    public List<TripEvent> Events { get; set; } = new();
    public string Status { get; set; } = "";
    public string Remarks { get; set; } = "";
}

public class FuelLog : ErpRecord
{
    public string SlipNo { get; set; } = "";
    public DateOnly? Date { get; set; }
    public string VehicleId { get; set; } = "";
    public string DriverId { get; set; } = "";
    public string TripId { get; set; } = "";
    public string Pump { get; set; } = "";
    public string City { get; set; } = "";
    public decimal Litres { get; set; }
    public decimal Rate { get; set; }
    public decimal Amount { get; set; }
    public decimal Odometer { get; set; }
    public string PaidBy { get; set; } = "";
    public string BillNo { get; set; } = "";
}

public class MaintenanceJob : ErpRecord
{
    public string JobNo { get; set; } = "";
    public DateOnly? Date { get; set; }
    public string VehicleId { get; set; } = "";
    public string JobType { get; set; } = "";
    public string Workshop { get; set; } = "";
    public decimal Odometer { get; set; }
    public string Description { get; set; } = "";
    public decimal PartsCost { get; set; }
    public decimal LabourCost { get; set; }
    public string BillNo { get; set; } = "";
    public DateOnly? CompletedOn { get; set; }
    public decimal NextServiceKm { get; set; }
    public string Status { get; set; } = "";
}

public class Tyre : ErpRecord
{
    public string SerialNo { get; set; } = "";
    public string Brand { get; set; } = "";
    public string Size { get; set; } = "";
    public string TyreType { get; set; } = "";
    public string VehicleId { get; set; } = "";
    public string Position { get; set; } = "";
    public DateOnly? FitDate { get; set; }
    public decimal FitKm { get; set; }
    public decimal ExpectedLifeKm { get; set; }
    public decimal Cost { get; set; }
    public string Status { get; set; } = "";
}
