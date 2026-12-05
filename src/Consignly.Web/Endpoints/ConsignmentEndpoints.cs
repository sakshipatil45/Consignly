using Consignly.Application;
namespace Consignly.Web.Endpoints;

public static class ConsignmentEndpoints
{
    public static IEndpointRouteBuilder MapConsignmentEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/consignments").WithTags("Consignments");

        group.MapPost("", RegisterAsync)
            .WithName("RegisterConsignment")
            .Produces<ConsignmentResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("/{id:guid}", GetByIdAsync)
            .WithName("GetConsignmentById")
            .Produces<ConsignmentResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/tracking/{trackingNumber}", GetByTrackingNumberAsync)
            .WithName("GetConsignmentByTrackingNumber")
            .Produces<ConsignmentResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return endpoints;
    }
    private static async Task<IResult> RegisterAsync(
        CreateConsignmentRequest request,
        ConsignmentService service,
        CancellationToken cancellationToken)
    {
        var result = await service.RegisterAsync(request, cancellationToken);
        if (result.ValidationErrors.Count > 0)
        {
            return Results.ValidationProblem(
                result.ValidationErrors.ToDictionary(item => item.Key, item => item.Value));
        }

        if (result.TrackingNumberConflict)
        {
            return Results.Problem(
                title: "Tracking number already registered",
                detail: "A consignment with this tracking number already exists.",
                statusCode: StatusCodes.Status409Conflict);
        }

        return Results.Created($"/api/consignments/{result.Consignment!.Id}", result.Consignment);
    }

    private static async Task<IResult> GetByIdAsync(
        Guid id,
        ConsignmentService service,
        CancellationToken cancellationToken)
    {
        var consignment = await service.GetByIdAsync(id, cancellationToken);
        return consignment is null
            ? Results.Problem(
                title: "Consignment not found",
                detail: "No consignment matches the supplied ID.",
                statusCode: StatusCodes.Status404NotFound)
            : Results.Ok(consignment);
    }

    private static async Task<IResult> GetByTrackingNumberAsync(
        string trackingNumber,
        ConsignmentService service,
        CancellationToken cancellationToken)
    {
        var consignment = await service.GetByTrackingNumberAsync(trackingNumber, cancellationToken);
        return consignment is null
            ? Results.Problem(
                title: "Consignment not found",
                detail: "No consignment matches the supplied tracking number.",
                statusCode: StatusCodes.Status404NotFound)
            : Results.Ok(consignment);
    }
}
