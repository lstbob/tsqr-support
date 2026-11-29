using System.Reflection;
using System.Xml.Linq;

namespace TSQR.Support.IntegrationTests;

public sealed class IntegrationGateTests
{
    [Fact]
    public void The_integration_tests_run_only_in_the_integration_gate()
    {
        var tests = typeof(IntegrationGateTests).Assembly.GetTypes()
            .SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(method => method.GetCustomAttributes<FactAttribute>(inherit: true).Any())
                .Select(method => $"{type.FullName}.{method.Name}"))
            .ToList();

        Assert.NotEmpty(tests);
        Assert.All(tests, name => Assert.Contains("Integration", name, StringComparison.Ordinal));
    }

    [Fact]
    public void The_integration_test_project_is_in_the_solution()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "TSQR.Support.slnx")))
            root = root.Parent;
        Assert.NotNull(root);

        var solution = XDocument.Load(Path.Combine(root.FullName, "TSQR.Support.slnx"));
        var projects = solution.Descendants("Project")
            .Select(project => (string?)project.Attribute("Path"))
            .ToList();

        Assert.Contains("tests/TSQR.Support.IntegrationTests/TSQR.Support.IntegrationTests.csproj", projects);
    }
}
