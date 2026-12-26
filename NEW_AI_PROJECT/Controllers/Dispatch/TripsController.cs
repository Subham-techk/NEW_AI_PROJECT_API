using Application_Layer.Common;
using Application_Layer.Dispatch.Interfaces;
using Business_Layer.Dispatch;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace NEW_AI_PROJECT.Controllers.Dispatch;

/// <summary>Trips. Advances, expenses and tracking events are part of the trip record.</summary>
[Authorize(Policy = AppPolicies.TenantUser)]
[Route("api/trips")]
public class TripsController : ApiControllerBase
{
    private readonly ITripService _tripService;

    public TripsController(ITripService tripService)
    {
        _tripService = tripService;
    }

    /// <summary>All records of the caller's company, newest first.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct) =>
        FromResult(await _tripService.GetAllAsync(ct));

    /// <summary>Create. The body is the full record, including the id made by the UI.</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] Trip request, CancellationToken ct) =>
        FromResult(await _tripService.CreateAsync(request, ct), StatusCodes.Status201Created);

    /// <summary>Replace the whole record with the body.</summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] Trip request, CancellationToken ct) =>
        FromResult(await _tripService.UpdateAsync(id, request, ct));

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id, CancellationToken ct) =>
        NoContentFromResult(await _tripService.DeleteAsync(id, ct));
}
