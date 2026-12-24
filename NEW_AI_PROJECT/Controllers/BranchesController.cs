using Application_Layer.Common;
using Application_Layer.Tenancy.DTOs;
using Application_Layer.Tenancy.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace NEW_AI_PROJECT.Controllers;

/// <summary>Branches of the caller's company. The company is taken from the token, never from the request.</summary>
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

    [HttpGet("{branchId:int}")]
    public async Task<IActionResult> GetById(int branchId, CancellationToken ct) =>
        FromResult(await _branchService.GetByIdAsync(branchId, ct));

    [HttpPost]
    [Authorize(Policy = AppPolicies.TenantAdmin)]
    public async Task<IActionResult> Create([FromBody] SaveBranchRequestDto request, CancellationToken ct) =>
        FromResult(await _branchService.CreateAsync(request, ct), StatusCodes.Status201Created);

    [HttpPut("{branchId:int}")]
    [Authorize(Policy = AppPolicies.TenantAdmin)]
    public async Task<IActionResult> Update(int branchId, [FromBody] SaveBranchRequestDto request, CancellationToken ct) =>
        FromResult(await _branchService.UpdateAsync(branchId, request, ct));

    [HttpPatch("{branchId:int}/status")]
    [Authorize(Policy = AppPolicies.TenantAdmin)]
    public async Task<IActionResult> SetActive(int branchId, [FromBody] SetActiveRequestDto request, CancellationToken ct) =>
        FromResult(await _branchService.SetActiveAsync(branchId, request.IsActive, ct));
}
