using Consignly.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Consignly.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddConsignlyInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Consignly");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "The 'ConnectionStrings:Consignly' SQL Server connection string is not configured.");
        }

        services.AddDbContext<ConsignlyDbContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<IConsignmentRepository, ConsignmentRepository>();
        return services;
    }
}
