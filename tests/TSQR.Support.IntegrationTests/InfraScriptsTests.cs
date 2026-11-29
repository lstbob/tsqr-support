namespace TSQR.Support.IntegrationTests;

public sealed class InfraScriptsTests : IDisposable
{
    private readonly string _workspace = Path.Combine(Path.GetTempPath(), "tsqr-support-infra-" + Guid.NewGuid().ToString("N"));

    public InfraScriptsTests() => Directory.CreateDirectory(_workspace);

    public void Dispose() => Directory.Delete(_workspace, recursive: true);

    [Fact]
    public void The_fixture_fails_clearly_when_the_init_scripts_are_missing()
    {
        var repository = Directory.CreateDirectory(Path.Combine(_workspace, "tsqr-support"));
        File.WriteAllText(Path.Combine(repository.FullName, "TSQR.Support.slnx"), "<Solution />");
        var start = Directory.CreateDirectory(Path.Combine(repository.FullName, "tests", "bin")).FullName;
        var sibling = Path.GetFullPath(Path.Combine(_workspace, "tsqr-deploy", "infra"));

        var error = Assert.Throws<InvalidOperationException>(() => InfraScripts.ResolveDirectory(null, start));

        Assert.Contains("TSQR_DEPLOY_INFRA_DIR", error.Message);
        Assert.Contains(sibling, error.Message);
    }

    [Fact]
    public void The_fixture_names_the_configured_folder_when_it_does_not_exist()
    {
        var repository = Directory.CreateDirectory(Path.Combine(_workspace, "tsqr-support"));
        File.WriteAllText(Path.Combine(repository.FullName, "TSQR.Support.slnx"), "<Solution />");
        var configured = Path.Combine(_workspace, "missing-infra");
        var sibling = Path.GetFullPath(Path.Combine(_workspace, "tsqr-deploy", "infra"));

        var error = Assert.Throws<InvalidOperationException>(
            () => InfraScripts.ResolveDirectory(configured, repository.FullName));

        Assert.Contains(configured, error.Message);
        Assert.Contains(sibling, error.Message);
    }

    [Fact]
    public void The_fixture_uses_the_configured_folder_before_the_sibling_folder()
    {
        var configured = Directory.CreateDirectory(Path.Combine(_workspace, "infra")).FullName;

        Assert.Equal(configured, InfraScripts.ResolveDirectory(configured, _workspace));
    }

    [Fact]
    public void The_fixture_fails_when_the_base_support_script_is_missing()
    {
        File.WriteAllText(Path.Combine(_workspace, "13-support-community.sql"), "SELECT 1;");

        var error = Assert.Throws<InvalidOperationException>(() => InfraScripts.SupportScripts(_workspace));

        Assert.Contains("04-support.sql", error.Message);
    }
}
