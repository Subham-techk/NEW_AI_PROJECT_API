using Business_Layer.Common;

namespace Business_Layer.Dispatch;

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
