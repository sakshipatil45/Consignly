using Consignly.Core;

namespace Consignly.Application;

public sealed record ConsignmentResponse(
    Guid Id,
    string TrackingNumber,
    string SenderName,
    string SenderContact,
    string RecipientName,
    string RecipientContact,
    string PickupAddress,
    string DeliveryAddress,
    string PackageDescription,
    ConsignmentStatus Status,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc)
{
    public static ConsignmentResponse From(Consignment consignment) =>
        new(
            consignment.Id,
            consignment.TrackingNumber,
            consignment.SenderName,
            consignment.SenderContact,
            consignment.RecipientName,
            consignment.RecipientContact,
            consignment.PickupAddress,
            consignment.DeliveryAddress,
            consignment.PackageDescription,
            consignment.Status,
            consignment.CreatedAtUtc,
            consignment.UpdatedAtUtc);
}
