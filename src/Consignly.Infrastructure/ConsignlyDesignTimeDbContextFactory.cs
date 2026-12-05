using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Consignly.Infrastructure;

public sealed class ConsignlyDesignTimeDbContextFactory : IDesignTimeDbContextFactory<ConsignlyDbContext>
{
    public ConsignlyDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Consignly")
            ?? "Server=localhost;Database=Consignly;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true";

        var options = new DbContextOptionsBuilder<ConsignlyDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        return new ConsignlyDbContext(options);
    }
}
