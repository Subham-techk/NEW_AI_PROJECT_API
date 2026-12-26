using Application_Layer.Common;
using Application_Layer.Sales.Interfaces;
using Business_Layer.Sales;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace NEW_AI_PROJECT.Controllers.Sales;

/// <summary>Quotations given to customers.</summary>
[Authorize(Policy = AppPolicies.TenantUser)]
[Route("api/quotations")]
public class QuotationsController : ApiControllerBase
{
    private readonly IQuotationService _quotationService;

    public QuotationsController(IQuotationService quotationService)
    {
        _quotationService = quotationService;
    }

    /// <summary>All records of the caller's company, newest first.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct) =>
        FromResult(await _quotationService.GetAllAsync(ct));

    /// <summary>Create. The body is the full record, including the id made by the UI.</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] Quotation request, CancellationToken ct) =>
        FromResult(await _quotationService.CreateAsync(request, ct), StatusCodes.Status201Created);

    /// <summary>Replace the whole record with the body.</summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] Quotation request, CancellationToken ct) =>
        FromResult(await _quotationService.UpdateAsync(id, request, ct));

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id, CancellationToken ct) =>
        NoContentFromResult(await _quotationService.DeleteAsync(id, ct));
}
