using Application_Layer.Common;
using Application_Layer.Fleet.Interfaces;
using Business_Layer.Fleet;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace NEW_AI_PROJECT.Controllers.Fleet;

/// <summary>Tyre stock and fitment.</summary>
[Authorize(Policy = AppPolicies.TenantUser)]
[Route("api/tyres")]
public class TyresController : ApiControllerBase
{
    private readonly ITyreService _tyreService;

    public TyresController(ITyreService tyreService)
    {
        _tyreService = tyreService;
    }

    /// <summary>All records of the caller's company, newest first.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct) =>
        FromResult(await _tyreService.GetAllAsync(ct));

    /// <summary>Create. The body is the full record, including the id made by the UI.</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] Tyre request, CancellationToken ct) =>
        FromResult(await _tyreService.CreateAsync(request, ct), StatusCodes.Status201Created);

    /// <summary>Replace the whole record with the body.</summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] Tyre request, CancellationToken ct) =>
        FromResult(await _tyreService.UpdateAsync(id, request, ct));

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id, CancellationToken ct) =>
        NoContentFromResult(await _tyreService.DeleteAsync(id, ct));
}
