using System.ComponentModel.DataAnnotations;

namespace Consignly.Application;

public sealed record CreateConsignmentRequest
{
    [Required, StringLength(64)]
    public string TrackingNumber { get; init; } = string.Empty;

    [Required, StringLength(120)]
    public string SenderName { get; init; } = string.Empty;

    [Required, StringLength(120)]
    public string SenderContact { get; init; } = string.Empty;

    [Required, StringLength(120)]
    public string RecipientName { get; init; } = string.Empty;

    [Required, StringLength(120)]
    public string RecipientContact { get; init; } = string.Empty;

    [Required, StringLength(500)]
    public string PickupAddress { get; init; } = string.Empty;

    [Required, StringLength(500)]
    public string DeliveryAddress { get; init; } = string.Empty;

    [Required, StringLength(1000)]
    public string PackageDescription { get; init; } = string.Empty;
}
