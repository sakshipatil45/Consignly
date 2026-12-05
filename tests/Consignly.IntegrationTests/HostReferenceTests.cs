using System.Net;
using System.Reflection;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Consignly.IntegrationTests;

[Collection("Host integration")]
public class HostReferenceTests
{
    [Fact]
    public void Web_and_infrastructure_assemblies_are_referenced()
    {
        Assert.Equal("Consignly.Web", typeof(Program).Assembly.GetName().Name);

        var path = Path.Combine(AppContext.BaseDirectory, "Consignly.Infrastructure.dll");
        var infrastructure = Assembly.LoadFrom(path);

        Assert.Equal("Consignly.Infrastructure", infrastructure.GetName().Name);
    }

    [Fact]
    public async Task Host_keeps_health_check_and_development_swagger_available()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        var health = await client.GetAsync("/health");
        var swagger = await client.GetAsync("/swagger/v1/swagger.json");

        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
        Assert.Equal(HttpStatusCode.OK, swagger.StatusCode);
        Assert.Contains("/api/consignments", await swagger.Content.ReadAsStringAsync());
    }
}
