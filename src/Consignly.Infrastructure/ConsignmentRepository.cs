using Consignly.Application;
using Consignly.Core;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Consignly.Infrastructure;

internal sealed class ConsignmentRepository(ConsignlyDbContext dbContext) : IConsignmentRepository
{
    public Task<Consignment?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Consignments
            .AsNoTracking()
            .SingleOrDefaultAsync(consignment => consignment.Id == id, cancellationToken);

    public Task<Consignment?> GetByTrackingNumberAsync(
        string trackingNumber,
        CancellationToken cancellationToken) =>
        dbContext.Consignments
            .AsNoTracking()
            .SingleOrDefaultAsync(consignment => consignment.TrackingNumber == trackingNumber, cancellationToken);

    public async Task<bool> AddAsync(Consignment consignment, CancellationToken cancellationToken)
    {
        dbContext.Consignments.Add(consignment);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            dbContext.Entry(consignment).State = EntityState.Detached;
            return false;
        }
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException exception) =>
        exception.GetBaseException() is SqlException { Number: 2601 or 2627 };
}
