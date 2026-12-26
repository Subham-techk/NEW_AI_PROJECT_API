using Application_Layer.Common;
using Application_Layer.Fleet.Interfaces;
using Business_Layer.Fleet;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace NEW_AI_PROJECT.Controllers.Fleet;

/// <summary>Fuel filled in vehicles.</summary>
[Authorize(Policy = AppPolicies.TenantUser)]
[Route("api/fuel-logs")]
public class FuelLogsController : ApiControllerBase
{
    private readonly IFuelLogService _fuelLogService;

    public FuelLogsController(IFuelLogService fuelLogService)
    {
        _fuelLogService = fuelLogService;
    }

    /// <summary>All records of the caller's company, newest first.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct) =>
        FromResult(await _fuelLogService.GetAllAsync(ct));

    /// <summary>Create. The body is the full record, including the id made by the UI.</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] FuelLog request, CancellationToken ct) =>
        FromResult(await _fuelLogService.CreateAsync(request, ct), StatusCodes.Status201Created);

    /// <summary>Replace the whole record with the body.</summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] FuelLog request, CancellationToken ct) =>
        FromResult(await _fuelLogService.UpdateAsync(id, request, ct));

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id, CancellationToken ct) =>
        NoContentFromResult(await _fuelLogService.DeleteAsync(id, ct));
}
