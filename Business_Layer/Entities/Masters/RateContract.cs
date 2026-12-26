using Business_Layer.Common;

namespace Business_Layer.Masters;

public class RateContract : ErpRecord
{
    public string ContractNo { get; set; } = "";
    public string CustomerId { get; set; } = "";
    public string From { get; set; } = "";
    public string To { get; set; } = "";
    public string VehicleType { get; set; } = "";
    public string Basis { get; set; } = "";
    public decimal Rate { get; set; }
    public decimal MinWeightTon { get; set; }
    public decimal LoadingCharge { get; set; }
    public decimal UnloadingCharge { get; set; }
    public decimal DetentionPerDay { get; set; }
    public int FreeDays { get; set; }
    public DateOnly? ValidFrom { get; set; }
    public DateOnly? ValidTo { get; set; }
    public string Status { get; set; } = "";
}
