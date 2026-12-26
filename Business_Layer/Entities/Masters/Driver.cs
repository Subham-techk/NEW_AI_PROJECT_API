using Business_Layer.Common;

namespace Business_Layer.Masters;

public class Driver : ErpRecord
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string Phone { get; set; } = "";
    public string AltPhone { get; set; } = "";
    public string Address { get; set; } = "";
    public string City { get; set; } = "";
    public string State { get; set; } = "";
    public string LicenceNo { get; set; } = "";
    public string LicenceType { get; set; } = "";
    public DateOnly? LicenceExpiry { get; set; }
    public string AadhaarLast4 { get; set; } = "";
    public DateOnly? JoinDate { get; set; }
    public decimal Salary { get; set; }
    public decimal BhattaPerDay { get; set; }
    public string BankName { get; set; } = "";
    public string AccountNo { get; set; } = "";
    public string Ifsc { get; set; } = "";
    public string EmergencyName { get; set; } = "";
    public string EmergencyPhone { get; set; } = "";
    public string Status { get; set; } = "";
    public List<DocumentRef> Documents { get; set; } = new();
}
