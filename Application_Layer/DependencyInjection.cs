using Application_Layer.Accounts.Interfaces;
using Application_Layer.Accounts.Services;
using Application_Layer.Company;
using Application_Layer.Dispatch.Interfaces;
using Application_Layer.Dispatch.Services;
using Application_Layer.Fleet.Interfaces;
using Application_Layer.Fleet.Services;
using Application_Layer.Masters.Interfaces;
using Application_Layer.Masters.Services;
using Application_Layer.Sales.Interfaces;
using Application_Layer.Sales.Services;
using Application_Layer.Security;
using Application_Layer.Security.Interfaces;
using Application_Layer.Security.Services;
using Application_Layer.Tenancy.Interfaces;
using Application_Layer.Tenancy.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Application_Layer;

public static class DependencyInjection
{
    /// <summary>Registers the services that hold the business rules. They reach the database only through repository interfaces.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Who may do what (answered once per request from the caller's role).
        services.AddScoped<IRoleAccess, RoleAccess>();

        // Company set-up.
        services.AddScoped<ICompanyService, CompanyService>();
        services.AddScoped<IAlertService, AlertService>();
        services.AddScoped<IBranchService, BranchService>();

        // One service per data resource: masters, security, sales, dispatch, fleet, accounts.
        services.AddScoped<ICustomerService, CustomerService>();
        services.AddScoped<IVendorService, VendorService>();
        services.AddScoped<IVehicleService, VehicleService>();
        services.AddScoped<IDriverService, DriverService>();
        services.AddScoped<IRouteService, RouteService>();
        services.AddScoped<IMaterialService, MaterialService>();
        services.AddScoped<IRateContractService, RateContractService>();
        services.AddScoped<IRoleService, RoleService>();
        services.AddScoped<IQuotationService, QuotationService>();
        services.AddScoped<IBookingService, BookingService>();
        services.AddScoped<ILorryReceiptService, LorryReceiptService>();
        services.AddScoped<ITripService, TripService>();
        services.AddScoped<IFuelLogService, FuelLogService>();
        services.AddScoped<IMaintenanceJobService, MaintenanceJobService>();
        services.AddScoped<ITyreService, TyreService>();
        services.AddScoped<IInvoiceService, InvoiceService>();
        services.AddScoped<IReceiptService, ReceiptService>();
        services.AddScoped<IVendorPaymentService, VendorPaymentService>();
        services.AddScoped<ISettlementService, SettlementService>();
        services.AddScoped<IVoucherService, VoucherService>();

        return services;
    }
}
