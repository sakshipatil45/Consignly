namespace Consignly.Application;

public sealed record CreateConsignmentResult(
    ConsignmentResponse? Consignment,
    IReadOnlyDictionary<string, string[]> ValidationErrors,
    bool TrackingNumberConflict)
{
    public bool Succeeded => Consignment is not null;

    public static CreateConsignmentResult Created(ConsignmentResponse consignment) =>
        new(consignment, new Dictionary<string, string[]>(), false);

    public static CreateConsignmentResult Invalid(IReadOnlyDictionary<string, string[]> errors) =>
        new(null, errors, false);

    public static CreateConsignmentResult Conflict() =>
        new(null, new Dictionary<string, string[]>(), true);
}
