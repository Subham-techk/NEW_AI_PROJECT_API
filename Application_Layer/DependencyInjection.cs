using Application_Layer.Tenancy.Interfaces;
using Application_Layer.Tenancy.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Application_Layer;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IBranchService, BranchService>();
        return services;
    }
}
