using Consignly.Core;

namespace Consignly.Application;

public interface IConsignmentRepository
{
    Task<Consignment?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<Consignment?> GetByTrackingNumberAsync(string trackingNumber, CancellationToken cancellationToken);
    Task<bool> AddAsync(Consignment consignment, CancellationToken cancellationToken);
}
