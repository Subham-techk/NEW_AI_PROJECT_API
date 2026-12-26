using Business_Layer.Common;

namespace Business_Layer.Accounts;

public class Settlement : ErpRecord
{
    public string SettlementNo { get; set; } = "";
    public DateOnly? Date { get; set; }
    public string TripId { get; set; } = "";
    public string DriverId { get; set; } = "";
    public decimal Advance { get; set; }
    public decimal Expenses { get; set; }

    /// <summary>Advance minus expenses. Positive: driver returns cash. Negative: company pays the driver.</summary>
    public decimal Balance { get; set; }
    public string Mode { get; set; } = "";
    public string Remarks { get; set; } = "";
}
