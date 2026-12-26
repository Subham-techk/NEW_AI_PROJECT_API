using Business_Layer.Common;

namespace Business_Layer.Masters;

public class RouteMaster : ErpRecord
{
    public string Code { get; set; } = "";
    public string From { get; set; } = "";
    public string To { get; set; } = "";
    public string Via { get; set; } = "";
    public decimal DistanceKm { get; set; }
    public int TransitDays { get; set; }
    public decimal TollEstimate { get; set; }
    public decimal DieselLitres { get; set; }
    public decimal DriverAdvance { get; set; }
    public string Status { get; set; } = "";
}
