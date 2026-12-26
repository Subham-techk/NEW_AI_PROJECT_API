using Business_Layer.Common;

namespace Business_Layer.Fleet;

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
