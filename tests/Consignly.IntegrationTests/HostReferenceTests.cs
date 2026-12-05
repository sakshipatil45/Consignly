using System.Reflection;

namespace Consignly.IntegrationTests;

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
}
