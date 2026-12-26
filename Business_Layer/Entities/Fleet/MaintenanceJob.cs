using Business_Layer.Common;

namespace Business_Layer.Fleet;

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
