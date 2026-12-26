using System.ComponentModel.DataAnnotations;
using Application_Layer.Common;

namespace Application_Layer.Company;

/// <summary>Company profile, same shape as <c>CompanyProfile</c> in the UI.</summary>
public class CompanyProfileDto
{
    [Required(AllowEmptyStrings = false, ErrorMessage = "Company name is required."), StringLength(200)]
    public string Name { get; set; } = "";

    [StringLength(200)]
    public string LegalName { get; set; } = "";

    [StringLength(50)]
    public string BusinessType { get; set; } = "";

    [StringLength(256)]
    public string Email { get; set; } = "";

    [StringLength(20)]
    public string Phone { get; set; } = "";

    [StringLength(200)]
    public string Website { get; set; } = "";

    [RegularExpression("^$|^[0-9]{2}[A-Za-z]{5}[0-9]{4}[A-Za-z][1-9A-Za-z][Zz][0-9A-Za-z]$", ErrorMessage = "GSTIN is not a valid 15-character GSTIN.")]
    public string Gstin { get; set; } = "";

    [RegularExpression("^$|^[A-Za-z]{5}[0-9]{4}[A-Za-z]$", ErrorMessage = "PAN is not a valid 10-character PAN.")]
    public string Pan { get; set; } = "";

    [StringLength(30)]
    public string Cin { get; set; } = "";

    [StringLength(30)]
    public string TransporterId { get; set; } = "";

    [StringLength(500)]
    public string Address { get; set; } = "";

    [StringLength(100)]
    public string City { get; set; } = "";

    [StringLength(100)]
    public string State { get; set; } = "";

    [StringLength(10)]
    public string Pincode { get; set; } = "";

    [StringLength(100)]
    public string BankName { get; set; } = "";

    [StringLength(200)]
    public string AccountName { get; set; } = "";

    [StringLength(30)]
    public string AccountNo { get; set; } = "";

    [StringLength(15)]
    public string Ifsc { get; set; } = "";

    [StringLength(100)]
    public string BankBranch { get; set; } = "";

    [StringLength(20)]
    public string GstMechanism { get; set; } = "";

    [StringLength(10)]
    public string LrPrefix { get; set; } = "";

    [StringLength(10)]
    public string TripPrefix { get; set; } = "";

    [StringLength(10)]
    public string InvoicePrefix { get; set; } = "";

    [Range(0, 365)]
    public int AlertDays { get; set; } = 30;

    public string LrTerms { get; set; } = "";

    public string InvoiceTerms { get; set; } = "";
}

public interface ICompanyService
{
    Task<Result<CompanyProfileDto>> GetAsync(CancellationToken ct = default);

    Task<Result<CompanyProfileDto>> UpdateAsync(CompanyProfileDto profile, CancellationToken ct = default);
}

/// <summary>Ids of the alerts the logged-in user has marked as read.</summary>
public interface IAlertService
{
    Task<Result<List<string>>> GetReadAsync(CancellationToken ct = default);

    /// <summary>Replaces the user's whole list with <paramref name="alertIds"/>.</summary>
    Task<Result<List<string>>> ReplaceReadAsync(IReadOnlyCollection<string> alertIds, CancellationToken ct = default);
}
