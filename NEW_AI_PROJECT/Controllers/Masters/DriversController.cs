using Application_Layer.Common;
using Application_Layer.Masters.Interfaces;
using Business_Layer.Masters;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace NEW_AI_PROJECT.Controllers.Masters;

/// <summary>Driver master. A driver's login is linked to this record by phone number.</summary>
[Authorize(Policy = AppPolicies.TenantUser)]
[Route("api/drivers")]
public class DriversController : ApiControllerBase
{
    private readonly IDriverService _driverService;

    public DriversController(IDriverService driverService)
    {
        _driverService = driverService;
    }

    /// <summary>All records of the caller's company, newest first.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct) =>
        FromResult(await _driverService.GetAllAsync(ct));

    /// <summary>Create. The body is the full record, including the id made by the UI.</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] Driver request, CancellationToken ct) =>
        FromResult(await _driverService.CreateAsync(request, ct), StatusCodes.Status201Created);

    /// <summary>Replace the whole record with the body.</summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] Driver request, CancellationToken ct) =>
        FromResult(await _driverService.UpdateAsync(id, request, ct));

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id, CancellationToken ct) =>
        NoContentFromResult(await _driverService.DeleteAsync(id, ct));
}
