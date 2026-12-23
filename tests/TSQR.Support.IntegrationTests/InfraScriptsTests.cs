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

    [Fact]
    public void The_fixture_lists_only_numbered_migration_scripts_in_ordinal_order()
    {
        var infra = Directory.CreateDirectory(Path.Combine(_workspace, "infra")).FullName;
        var migrations = Directory.CreateDirectory(Path.Combine(_workspace, "migrations", "tsqr_support")).FullName;
        foreach (var name in new[] { "0010_later.sql", "0002_ticket_comments.sql", "baseline.txt", "notes.sql", "0001_first.sql" })
            File.WriteAllText(Path.Combine(migrations, name), "SELECT 1;");

        var scripts = InfraScripts.MigrationScripts(infra).Select(Path.GetFileName).ToList();

        Assert.Equal(["0001_first.sql", "0002_ticket_comments.sql", "0010_later.sql"], scripts);
    }

    [Fact]
    public void The_fixture_finds_no_migration_scripts_when_the_migrations_folder_is_missing()
    {
        var infra = Directory.CreateDirectory(Path.Combine(_workspace, "infra")).FullName;

        Assert.Empty(InfraScripts.MigrationScripts(infra));
    }
}
