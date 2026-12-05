namespace Consignly.Core;

public sealed class Consignment
{
    private Consignment()
    {
    }

    public Guid Id { get; private set; }
    public string TrackingNumber { get; private set; } = string.Empty;
    public string SenderName { get; private set; } = string.Empty;
    public string SenderContact { get; private set; } = string.Empty;
    public string RecipientName { get; private set; } = string.Empty;
    public string RecipientContact { get; private set; } = string.Empty;
    public string PickupAddress { get; private set; } = string.Empty;
    public string DeliveryAddress { get; private set; } = string.Empty;
    public string PackageDescription { get; private set; } = string.Empty;
    public ConsignmentStatus Status { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }

    public static Consignment Register(
        string trackingNumber,
        string senderName,
        string senderContact,
        string recipientName,
        string recipientContact,
        string pickupAddress,
        string deliveryAddress,
        string packageDescription,
        DateTimeOffset registeredAtUtc)
    {
        return new Consignment
        {
            Id = Guid.NewGuid(),
            TrackingNumber = trackingNumber,
            SenderName = senderName,
            SenderContact = senderContact,
            RecipientName = recipientName,
            RecipientContact = recipientContact,
            PickupAddress = pickupAddress,
            DeliveryAddress = deliveryAddress,
            PackageDescription = packageDescription,
            Status = ConsignmentStatus.Registered,
            CreatedAtUtc = registeredAtUtc,
            UpdatedAtUtc = registeredAtUtc
        };
    }
}
