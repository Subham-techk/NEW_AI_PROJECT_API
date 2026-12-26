using Application_Layer.Common;
using Application_Layer.Accounts.Interfaces;
using Business_Layer.Accounts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace NEW_AI_PROJECT.Controllers.Accounts;

/// <summary>Accounting vouchers.</summary>
[Authorize(Policy = AppPolicies.TenantUser)]
[Route("api/vouchers")]
public class VouchersController : ApiControllerBase
{
    private readonly IVoucherService _voucherService;

    public VouchersController(IVoucherService voucherService)
    {
        _voucherService = voucherService;
    }

    /// <summary>All records of the caller's company, newest first.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct) =>
        FromResult(await _voucherService.GetAllAsync(ct));

    /// <summary>Create. The body is the full record, including the id made by the UI.</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] Voucher request, CancellationToken ct) =>
        FromResult(await _voucherService.CreateAsync(request, ct), StatusCodes.Status201Created);

    /// <summary>Replace the whole record with the body.</summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] Voucher request, CancellationToken ct) =>
        FromResult(await _voucherService.UpdateAsync(id, request, ct));

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id, CancellationToken ct) =>
        NoContentFromResult(await _voucherService.DeleteAsync(id, ct));
}
