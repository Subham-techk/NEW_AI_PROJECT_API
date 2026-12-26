using Application_Layer.Common;
using Application_Layer.Company;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace NEW_AI_PROJECT.Controllers;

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

/// <summary>Alerts the logged-in user has marked as read. Each user has their own list.</summary>
[Authorize(Policy = AppPolicies.TenantUser)]
[Route("api/alerts")]
public class AlertsController : ApiControllerBase
{
    private readonly IAlertService _alertService;

    public AlertsController(IAlertService alertService)
    {
        _alertService = alertService;
    }

    [HttpGet("read")]
    public async Task<IActionResult> GetRead(CancellationToken ct) =>
        FromResult(await _alertService.GetReadAsync(ct));

    /// <summary>The body is the full list of read alert ids; it replaces what was stored.</summary>
    [HttpPut("read")]
    public async Task<IActionResult> ReplaceRead([FromBody] List<string> alertIds, CancellationToken ct) =>
        FromResult(await _alertService.ReplaceReadAsync(alertIds, ct));
}
