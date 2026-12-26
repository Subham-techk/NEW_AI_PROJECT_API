namespace Business_Layer.Erp;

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

public class Material : ErpRecord
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string Hsn { get; set; } = "";
    public string Packing { get; set; } = "";
    public string Handling { get; set; } = "";
    public string Status { get; set; } = "";
}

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

/// <summary>
/// A role the company created, or its own version of a standard role (same name, e.g. "Dispatcher").
/// The UI's <c>Role</c>. Users carry the role by <see cref="Name"/>.
/// </summary>
public class TenantRole : ErpRecord
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";

    /// <summary>Menu routes the role may open, e.g. "/sales/bookings".</summary>
    public List<string> Permissions { get; set; } = new();
    public string Status { get; set; } = "";
}
