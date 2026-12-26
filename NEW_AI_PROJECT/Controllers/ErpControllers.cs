using Application_Layer.Common;
using Application_Layer.Erp;
using Business_Layer.Erp;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace NEW_AI_PROJECT.Controllers;

/// <summary>
/// The four endpoints every TMS data resource has (TMS_UI/docs/API.md, section 3):
/// GET list, POST create, PUT {id} replace, DELETE {id}.
/// The company comes from the token; which role may do what is decided in <see cref="ErpResources"/>.
/// </summary>
[Authorize(Policy = AppPolicies.TenantUser)]
public abstract class ErpRecordsController<T> : ApiControllerBase where T : ErpRecord
{
    private readonly IErpRecordService<T> _records;

    protected ErpRecordsController(IErpRecordService<T> records)
    {
        _records = records;
    }

    /// <summary>All records of the caller's company, newest first.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct) =>
        FromResult(await _records.GetAllAsync(ct));

    /// <summary>Create. The body is the full record including the id made by the UI.</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] T record, CancellationToken ct) =>
        FromResult(await _records.CreateAsync(record, ct), StatusCodes.Status201Created);

    /// <summary>Replace the record, including its nested lists, with the body.</summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] T record, CancellationToken ct) =>
        FromResult(await _records.UpdateAsync(id, record, ct));

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id, CancellationToken ct) =>
        NoContentFromResult(await _records.DeleteAsync(id, ct));
}

// ---- Masters -----------------------------------------------------------------

[Route("api/customers")]
public class CustomersController(IErpRecordService<Customer> records) : ErpRecordsController<Customer>(records);

[Route("api/vendors")]
public class VendorsController(IErpRecordService<Vendor> records) : ErpRecordsController<Vendor>(records);

[Route("api/vehicles")]
public class VehiclesController(IErpRecordService<Vehicle> records) : ErpRecordsController<Vehicle>(records);

[Route("api/drivers")]
public class DriversController(IErpRecordService<Driver> records) : ErpRecordsController<Driver>(records);

[Route("api/routes")]
public class RoutesController(IErpRecordService<RouteMaster> records) : ErpRecordsController<RouteMaster>(records);

[Route("api/materials")]
public class MaterialsController(IErpRecordService<Material> records) : ErpRecordsController<Material>(records);

[Route("api/rate-contracts")]
public class RateContractsController(IErpRecordService<RateContract> records) : ErpRecordsController<RateContract>(records);

// ---- Administration ----------------------------------------------------------

/// <summary>Roles &amp; Permissions. Every user reads them (the UI builds the menu from them); only Admin changes them.</summary>
[Route("api/roles")]
public class RolesController(IErpRecordService<TenantRole> records) : ErpRecordsController<TenantRole>(records);

// ---- Booking -----------------------------------------------------------------

[Route("api/quotations")]
public class QuotationsController(IErpRecordService<Quotation> records) : ErpRecordsController<Quotation>(records);

[Route("api/bookings")]
public class BookingsController(IErpRecordService<Booking> records) : ErpRecordsController<Booking>(records);

/// <summary>LR / Bilty. The proof of delivery (pod) is part of the LR record.</summary>
[Route("api/lorry-receipts")]
public class LorryReceiptsController(IErpRecordService<LorryReceipt> records) : ErpRecordsController<LorryReceipt>(records);

// ---- Dispatch and fleet ------------------------------------------------------

/// <summary>Trips. Advances, expenses and tracking events are part of the trip record.</summary>
[Route("api/trips")]
public class TripsController(IErpRecordService<Trip> records) : ErpRecordsController<Trip>(records);

[Route("api/fuel-logs")]
public class FuelLogsController(IErpRecordService<FuelLog> records) : ErpRecordsController<FuelLog>(records);

[Route("api/maintenance-jobs")]
public class MaintenanceJobsController(IErpRecordService<MaintenanceJob> records) : ErpRecordsController<MaintenanceJob>(records);

[Route("api/tyres")]
public class TyresController(IErpRecordService<Tyre> records) : ErpRecordsController<Tyre>(records);

// ---- Accounts ----------------------------------------------------------------

[Route("api/invoices")]
public class InvoicesController(IErpRecordService<FreightInvoice> records) : ErpRecordsController<FreightInvoice>(records);

[Route("api/receipts")]
public class ReceiptsController(IErpRecordService<Receipt> records) : ErpRecordsController<Receipt>(records);

[Route("api/vendor-payments")]
public class VendorPaymentsController(IErpRecordService<VendorPayment> records) : ErpRecordsController<VendorPayment>(records);

[Route("api/settlements")]
public class SettlementsController(IErpRecordService<Settlement> records) : ErpRecordsController<Settlement>(records);

[Route("api/vouchers")]
public class VouchersController(IErpRecordService<Voucher> records) : ErpRecordsController<Voucher>(records);
