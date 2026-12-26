using Business_Layer.Accounts;
using Business_Layer.Common;
using Business_Layer.Dispatch;
using Business_Layer.Fleet;
using Business_Layer.Masters;
using Business_Layer.Sales;
using Business_Layer.Security;

namespace Application_Layer.Security;

public enum ErpAction
{
    /// <summary>GET the list.</summary>
    Read,

    /// <summary>POST a new record or DELETE one.</summary>
    Write,

    /// <summary>PUT an existing record.</summary>
    Update
}

/// <summary>What the API needs to know about one data resource of the UI.</summary>
/// <param name="Path">URL part after /api, same as RESOURCE in the UI's api.config.ts.</param>
/// <param name="Label">Name used in messages, e.g. "Customer".</param>
/// <param name="NumberProperty">Property holding the document number / code / name that must be unique in a company, or null.</param>
/// <param name="NumberLabel">Name of that number in messages, e.g. "LR number".</param>
/// <param name="OpenRead">True when every signed-in user of the company may read the list; false when only office roles may.</param>
/// <param name="WriteScreens">Menu routes whose roles may POST and DELETE. Empty: Admin only.</param>
/// <param name="UpdateScreens">Menu routes whose roles may PUT. Empty: Admin only.</param>
public record ErpResource(
    string Path,
    string Label,
    string? NumberProperty,
    string? NumberLabel,
    bool OpenRead,
    string[] WriteScreens,
    string[] UpdateScreens);

/// <summary>
/// The data resources and which screens (menu routes) may change them. A role is a set of menu
/// routes (see <see cref="RolePermissions"/>), so "who may do what" follows the menus the Admin ticked.
/// <para>
/// UpdateScreens is wider than WriteScreens because one screen action in the UI saves several records:
/// marking a trip "Delivered" on Tracking also updates its LRs, bookings, vehicle and driver; raising an
/// invoice also updates the LRs it bills.
/// </para>
/// </summary>
public static class ErpResources
{
    private const string Trips = "/dispatch/trips";
    private const string Tracking = "/dispatch/tracking";

    private static readonly string[] AdminOnly = Array.Empty<string>();

    private static readonly Dictionary<Type, ErpResource> ByType = new()
    {
        // Masters
        [typeof(Customer)] = Own("customers", "Customer", nameof(Customer.Code), "Customer code", true, "/masters/customers"),
        [typeof(Vendor)] = Own("vendors", "Vendor", nameof(Vendor.Code), "Vendor code", false, "/masters/vendors"),
        [typeof(Vehicle)] = new("vehicles", "Vehicle", nameof(Vehicle.RegNo), "Vehicle number", true,
            new[] { "/masters/vehicles" }, new[] { "/masters/vehicles", Trips, Tracking }),
        [typeof(Driver)] = new("drivers", "Driver", nameof(Driver.Code), "Driver code", true,
            new[] { "/masters/drivers" }, new[] { "/masters/drivers", Trips, Tracking }),
        [typeof(RouteMaster)] = Own("routes", "Route", null, null, true, "/masters/routes"),
        [typeof(Material)] = Own("materials", "Material", nameof(Material.Code), "Material code", true, "/masters/materials"),
        [typeof(RateContract)] = Own("rate-contracts", "Rate contract", nameof(RateContract.ContractNo), "Contract number", false, "/masters/rates"),

        // Administration: every user reads the roles (the UI builds the menu from them); only Admin changes them.
        [typeof(TenantRole)] = new("roles", "Role", nameof(TenantRole.Name), "Role name", true, AdminOnly, AdminOnly),

        // Booking
        [typeof(Quotation)] = Own("quotations", "Quotation", nameof(Quotation.QuoteNo), "Quote number", false, "/sales/quotations"),
        [typeof(Booking)] = new("bookings", "Booking", nameof(Booking.BookingNo), "Booking number", true,
            new[] { "/sales/bookings", "/sales/quotations" },
            new[] { "/sales/bookings", "/sales/quotations", "/sales/lr", Trips, Tracking }),
        [typeof(LorryReceipt)] = new("lorry-receipts", "LR", nameof(LorryReceipt.LrNo), "LR number", true,
            new[] { "/sales/lr" },
            new[] { "/sales/lr", Trips, Tracking, "/dispatch/pod", "/accounts/invoices" }),

        // Dispatch and fleet
        [typeof(Trip)] = new("trips", "Trip", nameof(Trip.TripNo), "Trip number", true,
            new[] { Trips },
            new[] { Trips, Tracking, "/accounts/vendor-payments", "/accounts/settlements" }),
        [typeof(FuelLog)] = Own("fuel-logs", "Fuel entry", nameof(FuelLog.SlipNo), "Fuel slip number", true, "/fleet/fuel"),
        [typeof(MaintenanceJob)] = Own("maintenance-jobs", "Job card", nameof(MaintenanceJob.JobNo), "Job number", false, "/fleet/maintenance"),
        [typeof(Tyre)] = Own("tyres", "Tyre", nameof(Tyre.SerialNo), "Tyre serial number", false, "/fleet/tyres"),

        // Accounts
        [typeof(FreightInvoice)] = Own("invoices", "Invoice", nameof(FreightInvoice.InvoiceNo), "Invoice number", false, "/accounts/invoices"),
        [typeof(Receipt)] = Own("receipts", "Receipt", nameof(Receipt.ReceiptNo), "Receipt number", false, "/accounts/receipts"),
        [typeof(VendorPayment)] = Own("vendor-payments", "Transporter payment", nameof(VendorPayment.PaymentNo), "Payment number", false, "/accounts/vendor-payments"),
        [typeof(Settlement)] = Own("settlements", "Driver settlement", nameof(Settlement.SettlementNo), "Settlement number", false, "/accounts/settlements"),
        [typeof(Voucher)] = Own("vouchers", "Voucher", nameof(Voucher.VoucherNo), "Voucher number", false, "/accounts/vouchers")
    };

    public static IReadOnlyDictionary<Type, ErpResource> Map => ByType;

    public static ErpResource Of<T>() where T : ErpRecord => ByType[typeof(T)];

    /// <summary>A resource that only its own screen creates and changes.</summary>
    private static ErpResource Own(string path, string label, string? numberProperty, string? numberLabel, bool openRead, string screen) =>
        new(path, label, numberProperty, numberLabel, openRead, new[] { screen }, new[] { screen });
}
