using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Consignly.Application;
using Consignly.Core;
using Consignly.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Consignly.IntegrationTests;

[Collection("Host integration")]
public sealed class ConsignmentsApiTests
{
    private static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    [Fact]
    public async Task RegisterAndRetrieveConsignment_UsesRelationalPersistenceAndReturnsConflictForDuplicate()
    {
        using var factory = new ConsignlyApiFactory();
        await factory.InitializeDatabaseAsync();
        using var client = factory.CreateClient();
        var request = ValidRequest("track-001");

        var createResponse = await client.PostAsJsonAsync("/api/consignments", request);

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<ConsignmentResponse>(JsonOptions);
        Assert.NotNull(created);
        Assert.Equal("TRACK-001", created.TrackingNumber);
        Assert.Equal(ConsignmentStatus.Registered, created.Status);

        var byId = await client.GetFromJsonAsync<ConsignmentResponse>(
            $"/api/consignments/{created.Id}",
            JsonOptions);
        var byTracking = await client.GetFromJsonAsync<ConsignmentResponse>(
            "/api/consignments/tracking/track-001",
            JsonOptions);

        Assert.Equal(created.Id, byId?.Id);
        Assert.Equal(created.Id, byTracking?.Id);

        var duplicateResponse = await client.PostAsJsonAsync(
            "/api/consignments",
            ValidRequest("TRACK-001"));
        Assert.Equal(HttpStatusCode.Conflict, duplicateResponse.StatusCode);
    }

    [Fact]
    public async Task Endpoints_ReturnSafeValidationAndNotFoundResponses()
    {
        using var factory = new ConsignlyApiFactory();
        await factory.InitializeDatabaseAsync();
        using var client = factory.CreateClient();

        var invalidResponse = await client.PostAsJsonAsync(
            "/api/consignments",
            ValidRequest("TRACK-001") with { SenderName = "" });
        var missingResponse = await client.GetAsync(
            "/api/consignments/tracking/UNKNOWN");

        Assert.Equal(HttpStatusCode.BadRequest, invalidResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missingResponse.StatusCode);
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

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }

    private sealed class ConsignlyApiFactory : WebApplicationFactory<Program>
    {
        private readonly SqliteConnection _connection = new("Data Source=:memory:");

        public async Task InitializeDatabaseAsync()
        {
            await _connection.OpenAsync();
            await using var scope = Services.CreateAsyncScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ConsignlyDbContext>();
            await dbContext.Database.EnsureCreatedAsync();
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<ConsignlyDbContext>();
                services.RemoveAll<DbContextOptions<ConsignlyDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<ConsignlyDbContext>>();
                services.AddDbContext<ConsignlyDbContext>(options => options.UseSqlite(_connection));
            });
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                _connection.Dispose();
            }
        }
    }
}
