using Consignly.Application;
using Consignly.Core;

namespace Consignly.UnitTests;

public sealed class ConsignmentServiceTests
{
    [Fact]
    public async Task RegisterAsync_CreatesRegisteredConsignmentWithNormalizedTrackingNumber()
    {
        var service = new ConsignmentService(new InMemoryConsignmentRepository());

        var result = await service.RegisterAsync(ValidRequest("  track-001 "), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.NotNull(result.Consignment);
        Assert.Equal("TRACK-001", result.Consignment.TrackingNumber);
        Assert.Equal(ConsignmentStatus.Registered, result.Consignment.Status);
        Assert.Equal(TimeSpan.Zero, result.Consignment.CreatedAtUtc.Offset);
        Assert.Equal(result.Consignment.CreatedAtUtc, result.Consignment.UpdatedAtUtc);
    }

    [Fact]
    public async Task RegisterAsync_RejectsTrackingNumberAlreadyInUseIgnoringCase()
    {
        var repository = new InMemoryConsignmentRepository();
        var service = new ConsignmentService(repository);

        var first = await service.RegisterAsync(ValidRequest("track-001"), CancellationToken.None);
        var duplicate = await service.RegisterAsync(ValidRequest("TRACK-001"), CancellationToken.None);

        Assert.True(first.Succeeded);
        Assert.True(duplicate.TrackingNumberConflict);
        Assert.False(duplicate.Succeeded);
    }

    [Fact]
    public async Task RegisterAsync_ReturnsFieldValidationErrorsWithoutPersisting()
    {
        var repository = new InMemoryConsignmentRepository();
        var service = new ConsignmentService(repository);

        var result = await service.RegisterAsync(
            ValidRequest("TRACK-001") with { SenderName = "" },
            CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Contains(nameof(CreateConsignmentRequest.SenderName), result.ValidationErrors.Keys);
        Assert.Empty(repository.Consignments);
    }

    private static CreateConsignmentRequest ValidRequest(string trackingNumber) => new()
    {
        TrackingNumber = trackingNumber,
        SenderName = "Sender",
        SenderContact = "sender@example.test",
        RecipientName = "Recipient",
        RecipientContact = "recipient@example.test",
        PickupAddress = "1 Sender Street",
        DeliveryAddress = "2 Recipient Street",
        PackageDescription = "Books"
    };

    private sealed class InMemoryConsignmentRepository : IConsignmentRepository
    {
        public List<Consignment> Consignments { get; } = [];

        public Task<Consignment?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(Consignments.SingleOrDefault(item => item.Id == id));

        public Task<Consignment?> GetByTrackingNumberAsync(
            string trackingNumber,
            CancellationToken cancellationToken) =>
            Task.FromResult(Consignments.SingleOrDefault(item => item.TrackingNumber == trackingNumber));

        public Task<bool> AddAsync(Consignment consignment, CancellationToken cancellationToken)
        {
            if (Consignments.Any(item => item.TrackingNumber == consignment.TrackingNumber))
            {
                return Task.FromResult(false);
            }

            Consignments.Add(consignment);
            return Task.FromResult(true);
        }
    }
}
