using Application_Layer.Accounts.Interfaces;
using Application_Layer.Common;
using Application_Layer.Company;
using Application_Layer.Dispatch.Interfaces;
using Application_Layer.Fleet.Interfaces;
using Application_Layer.Masters.Interfaces;
using Application_Layer.Sales.Interfaces;
using Application_Layer.Security.Interfaces;
using Application_Layer.Tenancy.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Persistence_Layer.Repositories.Accounts;
using Persistence_Layer.Repositories.Common;
using Persistence_Layer.Repositories.Company;
using Persistence_Layer.Repositories.Dispatch;
using Persistence_Layer.Repositories.Fleet;
using Persistence_Layer.Repositories.Masters;
using Persistence_Layer.Repositories.Sales;
using Persistence_Layer.Repositories.Security;
using Persistence_Layer.Repositories.Tenancy;

namespace Persistence_Layer;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the database (AppDbContext) and the repositories that run the LINQ queries and stored procedures.
    /// The host must also register an ICurrentUser implementation, because AppDbContext filters by the caller's company.
    /// </summary>
    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is missing.");

        services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString));

        // Company set-up.
        services.AddScoped<ICompanyRepository, CompanyRepository>();
        services.AddScoped<IAlertRepository, AlertRepository>();
        services.AddScoped<IBranchRepository, BranchRepository>();

        // Stored procedure that tells whether a record is still used by other records.
        services.AddScoped<IRecordUsage, RecordUsage>();

        // One repository per data resource: masters, security, sales, dispatch, fleet, accounts.
        services.AddScoped<ICustomerRepository, CustomerRepository>();
        services.AddScoped<IVendorRepository, VendorRepository>();
        services.AddScoped<IVehicleRepository, VehicleRepository>();
        services.AddScoped<IDriverRepository, DriverRepository>();
        services.AddScoped<IRouteRepository, RouteRepository>();
        services.AddScoped<IMaterialRepository, MaterialRepository>();
        services.AddScoped<IRateContractRepository, RateContractRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<IQuotationRepository, QuotationRepository>();
        services.AddScoped<IBookingRepository, BookingRepository>();
        services.AddScoped<ILorryReceiptRepository, LorryReceiptRepository>();
        services.AddScoped<ITripRepository, TripRepository>();
        services.AddScoped<IFuelLogRepository, FuelLogRepository>();
        services.AddScoped<IMaintenanceJobRepository, MaintenanceJobRepository>();
        services.AddScoped<ITyreRepository, TyreRepository>();
        services.AddScoped<IInvoiceRepository, InvoiceRepository>();
        services.AddScoped<IReceiptRepository, ReceiptRepository>();
        services.AddScoped<IVendorPaymentRepository, VendorPaymentRepository>();
        services.AddScoped<ISettlementRepository, SettlementRepository>();
        services.AddScoped<IVoucherRepository, VoucherRepository>();

        return services;
    }
}
