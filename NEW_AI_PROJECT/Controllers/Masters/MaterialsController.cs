using Application_Layer.Common;
using Application_Layer.Masters.Interfaces;
using Business_Layer.Masters;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace NEW_AI_PROJECT.Controllers.Masters;

/// <summary>Material master.</summary>
[Authorize(Policy = AppPolicies.TenantUser)]
[Route("api/materials")]
public class MaterialsController : ApiControllerBase
{
    private readonly IMaterialService _materialService;

    public MaterialsController(IMaterialService materialService)
    {
        _materialService = materialService;
    }

    /// <summary>All records of the caller's company, newest first.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct) =>
        FromResult(await _materialService.GetAllAsync(ct));

    /// <summary>Create. The body is the full record, including the id made by the UI.</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] Material request, CancellationToken ct) =>
        FromResult(await _materialService.CreateAsync(request, ct), StatusCodes.Status201Created);

    /// <summary>Replace the whole record with the body.</summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] Material request, CancellationToken ct) =>
        FromResult(await _materialService.UpdateAsync(id, request, ct));

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id, CancellationToken ct) =>
        NoContentFromResult(await _materialService.DeleteAsync(id, ct));
}
