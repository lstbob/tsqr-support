using Testcontainers.PostgreSql;

namespace TSQR.Support.IntegrationTests;

internal static class InfraScripts
{
    public const string EnvironmentVariable = "TSQR_DEPLOY_INFRA_DIR";
    public const string SolutionFile = "TSQR.Support.slnx";
    public const string BaseScript = "04-support.sql";

    public static string ResolveDirectory() =>
        ResolveDirectory(Environment.GetEnvironmentVariable(EnvironmentVariable), AppContext.BaseDirectory);

    public static string ResolveDirectory(string? configuredDirectory, string startDirectory)
    {
        var searched = new List<string>();

        if (!string.IsNullOrWhiteSpace(configuredDirectory))
        {
            var configured = Path.GetFullPath(configuredDirectory);
            if (Directory.Exists(configured))
                return configured;
            searched.Add(configured);
        }
        else
        {
            searched.Add($"{EnvironmentVariable} (not set)");
        }

        var root = FindRepositoryRoot(startDirectory);
        if (root is not null)
        {
            var sibling = Path.GetFullPath(Path.Combine(root, "..", "tsqr-deploy", "infra"));
            if (Directory.Exists(sibling))
                return sibling;
            searched.Add(sibling);
        }
        else
        {
            searched.Add($"no folder above {Path.GetFullPath(startDirectory)} contains {SolutionFile}");
        }

        throw new InvalidOperationException(
            "The tsqr-deploy init scripts were not found. Set TSQR_DEPLOY_INFRA_DIR or check out tsqr-deploy next to tsqr-support. Searched: "
            + string.Join(", ", searched));
    }

    public static IReadOnlyList<string> SupportScripts(string directory)
    {
        var scripts = Directory.GetFiles(directory, "*-support*.sql")
            .OrderBy(Path.GetFileName, StringComparer.Ordinal)
            .ToList();

        if (!scripts.Any(path => string.Equals(Path.GetFileName(path), BaseScript, StringComparison.Ordinal)))
            throw new InvalidOperationException(
                $"The support init script {BaseScript} was not found in {directory}.");

        return scripts;
    }

    public static IReadOnlyList<string> MigrationScripts(string infraDirectory)
    {
        var directory = Path.GetFullPath(Path.Combine(infraDirectory, "..", "migrations", "tsqr_support"));
        if (!Directory.Exists(directory))
            return [];

        return Directory.GetFiles(directory, "*.sql")
            .Where(path => System.Text.RegularExpressions.Regex.IsMatch(
                Path.GetFileName(path), @"^\d{4}_.*\.sql$"))
            .OrderBy(Path.GetFileName, StringComparer.Ordinal)
            .ToList();
    }

    public static async Task ApplyAsync(PostgreSqlContainer container)
    {
        var infra = ResolveDirectory();
        foreach (var path in SupportScripts(infra))
            await RunAsync(container, path, await File.ReadAllTextAsync(path));

        foreach (var path in MigrationScripts(infra))
            await RunAsync(container, path,
                "\\connect tsqr_support\n"
                + "CREATE TABLE IF NOT EXISTS \"_SchemaVersions\" (schemaversionsid SERIAL PRIMARY KEY, scriptname VARCHAR(255) NOT NULL UNIQUE, applied TIMESTAMP NOT NULL DEFAULT now());\n"
                + await File.ReadAllTextAsync(path));
    }

    private static async Task RunAsync(PostgreSqlContainer container, string path, string script)
    {
        var result = await container.ExecScriptAsync("\\set ON_ERROR_STOP on\n" + script);
        if (result.ExitCode != 0)
            throw new InvalidOperationException(
                $"Init script {Path.GetFileName(path)} failed: {result.Stderr}");
    }

    private static string? FindRepositoryRoot(string startDirectory)
    {
        for (var directory = new DirectoryInfo(Path.GetFullPath(startDirectory));
             directory is not null;
             directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, SolutionFile)))
                return directory.FullName;
        }

        return null;
    }
}
