using Business_Layer.Common;

namespace Business_Layer.Masters;

public class Vehicle : ErpRecord
{
    public string RegNo { get; set; } = "";
    public string Type { get; set; } = "";
    public string Make { get; set; } = "";
    public string Model { get; set; } = "";
    public int Year { get; set; }
    public string Ownership { get; set; } = "";
    public decimal CapacityTon { get; set; }
    public string FuelType { get; set; } = "";
    public decimal Kmpl { get; set; }
    public decimal Odometer { get; set; }
    public string ChassisNo { get; set; } = "";
    public string EngineNo { get; set; } = "";
    public string GpsId { get; set; } = "";
    public string FastagId { get; set; } = "";
    public string DriverId { get; set; } = "";
    public string Status { get; set; } = "";
    public string InsuranceNo { get; set; } = "";
    public DateOnly? InsuranceExpiry { get; set; }
    public DateOnly? FitnessExpiry { get; set; }
    public string PermitType { get; set; } = "";
    public DateOnly? PermitExpiry { get; set; }
    public DateOnly? PucExpiry { get; set; }
    public DateOnly? RoadTaxExpiry { get; set; }
    public decimal NextServiceKm { get; set; }
    public List<DocumentRef> Documents { get; set; } = new();
}
