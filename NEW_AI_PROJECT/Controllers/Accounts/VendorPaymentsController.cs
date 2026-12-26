using Application_Layer.Common;
using Application_Layer.Accounts.Interfaces;
using Business_Layer.Accounts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace NEW_AI_PROJECT.Controllers.Accounts;

/// <summary>Payments made to vendors (transporters).</summary>
[Authorize(Policy = AppPolicies.TenantUser)]
[Route("api/vendor-payments")]
public class VendorPaymentsController : ApiControllerBase
{
    private readonly IVendorPaymentService _vendorPaymentService;

    public VendorPaymentsController(IVendorPaymentService vendorPaymentService)
    {
        _vendorPaymentService = vendorPaymentService;
    }

    /// <summary>All records of the caller's company, newest first.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct) =>
        FromResult(await _vendorPaymentService.GetAllAsync(ct));

    /// <summary>Create. The body is the full record, including the id made by the UI.</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] VendorPayment request, CancellationToken ct) =>
        FromResult(await _vendorPaymentService.CreateAsync(request, ct), StatusCodes.Status201Created);

    /// <summary>Replace the whole record with the body.</summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] VendorPayment request, CancellationToken ct) =>
        FromResult(await _vendorPaymentService.UpdateAsync(id, request, ct));

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id, CancellationToken ct) =>
        NoContentFromResult(await _vendorPaymentService.DeleteAsync(id, ct));
}
