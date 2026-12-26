using Business_Layer.Common;

namespace Business_Layer.Masters;

public class Customer : ErpRecord
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string PartyType { get; set; } = "";
    public string Category { get; set; } = "";
    public string Status { get; set; } = "";
    public string GstType { get; set; } = "";
    public string Gstin { get; set; } = "";
    public string Pan { get; set; } = "";
    public string Tan { get; set; } = "";
    public string Cin { get; set; } = "";
    public string Msme { get; set; } = "";
    public string Address { get; set; } = "";
    public string City { get; set; } = "";
    public string State { get; set; } = "";
    public string Pincode { get; set; } = "";
    public List<Contact> Contacts { get; set; } = new();
    public List<SiteAddress> Sites { get; set; } = new();
    public decimal CreditLimit { get; set; }
    public int CreditDays { get; set; }
    public decimal OpeningBalance { get; set; }
    public string GstMechanism { get; set; } = "";
    public decimal TdsPct { get; set; }
    public string BillingCycle { get; set; } = "";
    public string FreightTerms { get; set; } = "";
    public string PodRequired { get; set; } = "";
    public List<DocumentRef> Documents { get; set; } = new();
    public string Remarks { get; set; } = "";
}
