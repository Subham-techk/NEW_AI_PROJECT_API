using Business_Layer.Common;

namespace Business_Layer.Fleet;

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
