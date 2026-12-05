using System.ComponentModel.DataAnnotations;
using Consignly.Core;

namespace Consignly.Application;

public sealed class ConsignmentService(IConsignmentRepository repository)
{
    public async Task<CreateConsignmentResult> RegisterAsync(
        CreateConsignmentRequest request,
        CancellationToken cancellationToken)
    {
        var validationErrors = Validate(request);
        if (validationErrors.Count > 0)
        {
            return CreateConsignmentResult.Invalid(validationErrors);
        }

        var trackingNumber = NormalizeTrackingNumber(request.TrackingNumber);
        if (await repository.GetByTrackingNumberAsync(trackingNumber, cancellationToken) is not null)
        {
            return CreateConsignmentResult.Conflict();
        }

        var registeredAtUtc = DateTimeOffset.UtcNow;
        var consignment = Consignment.Register(
            trackingNumber,
            request.SenderName.Trim(),
            request.SenderContact.Trim(),
            request.RecipientName.Trim(),
            request.RecipientContact.Trim(),
            request.PickupAddress.Trim(),
            request.DeliveryAddress.Trim(),
            request.PackageDescription.Trim(),
            registeredAtUtc);

        return await repository.AddAsync(consignment, cancellationToken)
            ? CreateConsignmentResult.Created(ConsignmentResponse.From(consignment))
            : CreateConsignmentResult.Conflict();
    }

    public async Task<ConsignmentResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var consignment = await repository.GetByIdAsync(id, cancellationToken);
        return consignment is null ? null : ConsignmentResponse.From(consignment);
    }

    public async Task<ConsignmentResponse?> GetByTrackingNumberAsync(
        string trackingNumber,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(trackingNumber))
        {
            return null;
        }

        var consignment = await repository.GetByTrackingNumberAsync(
            NormalizeTrackingNumber(trackingNumber),
            cancellationToken);
        return consignment is null ? null : ConsignmentResponse.From(consignment);
    }

    private static Dictionary<string, string[]> Validate(CreateConsignmentRequest request)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(request, new ValidationContext(request), results, validateAllProperties: true);

        return results
            .SelectMany(result => result.MemberNames.Select(member => (Member: member, Error: result.ErrorMessage ?? "The value is invalid.")))
            .GroupBy(item => item.Member)
            .ToDictionary(group => group.Key, group => group.Select(item => item.Error).ToArray());
    }

    private static string NormalizeTrackingNumber(string trackingNumber) =>
        trackingNumber.Trim().ToUpperInvariant();
}
