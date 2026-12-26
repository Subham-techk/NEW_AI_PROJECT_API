using Application_Layer.Common;
using Application_Layer.Sales.Interfaces;
using Business_Layer.Sales;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace NEW_AI_PROJECT.Controllers.Sales;

/// <summary>LR / Bilty. The proof of delivery (pod) is part of the LR record.</summary>
[Authorize(Policy = AppPolicies.TenantUser)]
[Route("api/lorry-receipts")]
public class LorryReceiptsController : ApiControllerBase
{
    private readonly ILorryReceiptService _lorryReceiptService;

    public LorryReceiptsController(ILorryReceiptService lorryReceiptService)
    {
        _lorryReceiptService = lorryReceiptService;
    }

    /// <summary>All records of the caller's company, newest first.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct) =>
        FromResult(await _lorryReceiptService.GetAllAsync(ct));

    /// <summary>Create. The body is the full record, including the id made by the UI.</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] LorryReceipt request, CancellationToken ct) =>
        FromResult(await _lorryReceiptService.CreateAsync(request, ct), StatusCodes.Status201Created);

    /// <summary>Replace the whole record with the body.</summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] LorryReceipt request, CancellationToken ct) =>
        FromResult(await _lorryReceiptService.UpdateAsync(id, request, ct));

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id, CancellationToken ct) =>
        NoContentFromResult(await _lorryReceiptService.DeleteAsync(id, ct));
}
