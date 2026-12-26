using Business_Layer.Common;

namespace Business_Layer.Masters;

public class Vendor : ErpRecord
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string VendorType { get; set; } = "";
    public string Status { get; set; } = "";
    public string ContactName { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Email { get; set; } = "";
    public string Gstin { get; set; } = "";
    public string Pan { get; set; } = "";
    public string Address { get; set; } = "";
    public string City { get; set; } = "";
    public string State { get; set; } = "";
    public string Pincode { get; set; } = "";
    public decimal TdsPct { get; set; }
    public int CreditDays { get; set; }
    public decimal OpeningBalance { get; set; }
    public string BankName { get; set; } = "";
    public string AccountNo { get; set; } = "";
    public string Ifsc { get; set; } = "";
    public List<DocumentRef> Documents { get; set; } = new();
}
