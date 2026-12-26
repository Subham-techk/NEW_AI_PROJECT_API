using Application_Layer.Common;
using Application_Layer.Tenancy.DTOs;
using Application_Layer.Tenancy.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace NEW_AI_PROJECT.Controllers.Tenancy;

/// <summary>Branches of the caller's company. Everyone in the company can read them; Admin, or a role with the Branches screen, can change them.</summary>
[Authorize(Policy = AppPolicies.TenantUser)]
[Route("api/branches")]
public class BranchesController : ApiControllerBase
{
    private readonly IBranchService _branchService;

    public BranchesController(IBranchService branchService)
    {
        _branchService = branchService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct) =>
        FromResult(await _branchService.GetAllAsync(ct));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] BranchDto request, CancellationToken ct) =>
        FromResult(await _branchService.CreateAsync(request, ct), StatusCodes.Status201Created);

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] BranchDto request, CancellationToken ct) =>
        FromResult(await _branchService.UpdateAsync(id, request, ct));

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id, CancellationToken ct) =>
        NoContentFromResult(await _branchService.DeleteAsync(id, ct));
}
