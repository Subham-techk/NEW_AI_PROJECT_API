using Application_Layer.Common;
using Application_Layer.Fleet.Interfaces;
using Business_Layer.Fleet;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace NEW_AI_PROJECT.Controllers.Fleet;

/// <summary>Vehicle maintenance and repair jobs.</summary>
[Authorize(Policy = AppPolicies.TenantUser)]
[Route("api/maintenance-jobs")]
public class MaintenanceJobsController : ApiControllerBase
{
    private readonly IMaintenanceJobService _maintenanceJobService;

    public MaintenanceJobsController(IMaintenanceJobService maintenanceJobService)
    {
        _maintenanceJobService = maintenanceJobService;
    }

    /// <summary>All records of the caller's company, newest first.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct) =>
        FromResult(await _maintenanceJobService.GetAllAsync(ct));

    /// <summary>Create. The body is the full record, including the id made by the UI.</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] MaintenanceJob request, CancellationToken ct) =>
        FromResult(await _maintenanceJobService.CreateAsync(request, ct), StatusCodes.Status201Created);

    /// <summary>Replace the whole record with the body.</summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] MaintenanceJob request, CancellationToken ct) =>
        FromResult(await _maintenanceJobService.UpdateAsync(id, request, ct));

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id, CancellationToken ct) =>
        NoContentFromResult(await _maintenanceJobService.DeleteAsync(id, ct));
}
