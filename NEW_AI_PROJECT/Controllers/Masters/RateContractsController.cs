using Application_Layer.Common;
using Application_Layer.Masters.Interfaces;
using Business_Layer.Masters;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace NEW_AI_PROJECT.Controllers.Masters;

/// <summary>Rate contracts agreed with customers.</summary>
[Authorize(Policy = AppPolicies.TenantUser)]
[Route("api/rate-contracts")]
public class RateContractsController : ApiControllerBase
{
    private readonly IRateContractService _rateContractService;

    public RateContractsController(IRateContractService rateContractService)
    {
        _rateContractService = rateContractService;
    }

    /// <summary>All records of the caller's company, newest first.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct) =>
        FromResult(await _rateContractService.GetAllAsync(ct));

    /// <summary>Create. The body is the full record, including the id made by the UI.</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] RateContract request, CancellationToken ct) =>
        FromResult(await _rateContractService.CreateAsync(request, ct), StatusCodes.Status201Created);

    /// <summary>Replace the whole record with the body.</summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] RateContract request, CancellationToken ct) =>
        FromResult(await _rateContractService.UpdateAsync(id, request, ct));

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id, CancellationToken ct) =>
        NoContentFromResult(await _rateContractService.DeleteAsync(id, ct));
}
