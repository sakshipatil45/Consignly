using Consignly.Core;
using Microsoft.EntityFrameworkCore;

namespace Consignly.Infrastructure;

public sealed class ConsignlyDbContext(DbContextOptions<ConsignlyDbContext> options) : DbContext(options)
{
    public DbSet<Consignment> Consignments => Set<Consignment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new ConsignmentConfiguration());
    }
}
