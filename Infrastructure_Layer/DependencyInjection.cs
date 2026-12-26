using Application_Layer.Auth.Interfaces;
using Application_Layer.Company;
using Application_Layer.Erp;
using Application_Layer.Tenancy.Interfaces;
using Application_Layer.Users.Interfaces;
using Infrastructure_Layer.Company;
using Infrastructure_Layer.Erp;
using Infrastructure_Layer.Identity;
using Infrastructure_Layer.Persistence;
using Infrastructure_Layer.Tenancy;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure_Layer;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the database, Identity and the services implemented in this layer.
    /// The host must also register an ICurrentUser implementation.
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is missing.");

        services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString));

        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;

                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequiredLength = 8;

                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<AppDbContext>();

        services.AddOptions<JwtSettings>()
            .Bind(configuration.GetSection(JwtSettings.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IBranchRepository, BranchRepository>();
        services.AddScoped<ICompanyService, CompanyService>();
        services.AddScoped<IAlertService, AlertService>();
        services.AddScoped<IRecordUsage, RecordUsage>();
        services.AddScoped<IRoleAccess, RoleAccess>();

        // One generic service serves all 20 data resources (customers, vehicles, LRs, trips, invoices ...).
        services.AddScoped(typeof(IErpRecordService<>), typeof(ErpRecordService<>));

        return services;
    }
}
