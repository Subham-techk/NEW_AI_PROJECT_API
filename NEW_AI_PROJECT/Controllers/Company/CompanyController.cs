using Application_Layer.Common;
using Application_Layer.Company;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace NEW_AI_PROJECT.Controllers.Company;

/// <summary>Profile of the caller's own company. The company is taken from the token, never from the request.</summary>
[Authorize(Policy = AppPolicies.TenantUser)]
[Route("api/company")]
public class CompanyController : ApiControllerBase
{
    private readonly ICompanyService _companyService;

    public CompanyController(ICompanyService companyService)
    {
        _companyService = companyService;
    }

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct) =>
        FromResult(await _companyService.GetAsync(ct));

    /// <summary>Admin, or a role with the Company Profile screen.</summary>
    [HttpPut]
    public async Task<IActionResult> Update([FromBody] CompanyProfileDto profile, CancellationToken ct) =>
        FromResult(await _companyService.UpdateAsync(profile, ct));
}
