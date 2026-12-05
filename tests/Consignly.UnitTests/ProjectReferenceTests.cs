using System.Reflection;

namespace Consignly.UnitTests;

public class ProjectReferenceTests
{
    [Fact]
    public void Core_and_application_assemblies_are_referenced()
    {
        var core = Load("Consignly.Core.dll");
        var application = Load("Consignly.Application.dll");

        Assert.Equal("Consignly.Core", core.GetName().Name);
        Assert.Equal("Consignly.Application", application.GetName().Name);
    }

    private static Assembly Load(string fileName)
    {
        var path = Path.Combine(AppContext.BaseDirectory, fileName);
        return Assembly.LoadFrom(path);
    }
}
