using Dapper;
using Npgsql;

namespace TSQR.Support.IntegrationTests;

[Collection(IntegrationCollection.Name)]
public sealed class SchemaScriptTests(PostgresFixture fixture)
{
    [Fact]
    public async Task The_support_init_scripts_can_run_again()
    {
        var error = await Record.ExceptionAsync(fixture.ReapplyScriptsAsync);

        Assert.Null(error);
        var communityId = PostgresFixture.NextCommunityId();
        var id = await ApiData.SubmitTicketAsync(fixture.MemberClient(communityId), ApiData.UniqueName("After re-run"));
        Assert.True(id > 0);
    }

    [Fact]
    public async Task The_ticket_comments_table_exists_after_the_init_scripts_run_a_second_time()
    {
        await fixture.ReapplyScriptsAsync();

        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        var table = await connection.ExecuteScalarAsync<long>(
            "SELECT COUNT(*) FROM information_schema.tables WHERE LOWER(table_name) = 'ticketcomments'");
        Assert.Equal(1, table);
        var scripts = InfraScripts.SupportScripts(InfraScripts.ResolveDirectory()).Select(Path.GetFileName).ToList();
        Assert.Contains("42-support-ticket-comments.sql", scripts);
    }

    [Fact]
    public async Task The_support_database_was_created_from_the_tsqr_deploy_support_init_scripts()
    {
        var directory = InfraScripts.ResolveDirectory();
        var scripts = InfraScripts.SupportScripts(directory).Select(Path.GetFileName).ToList();

        Assert.Equal(scripts.Order(StringComparer.Ordinal), scripts);
        Assert.Contains("04-support.sql", scripts);
        Assert.All(scripts, name => Assert.Contains("-support", name, StringComparison.Ordinal));

        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        var version = await connection.ExecuteScalarAsync<string>("SHOW server_version");
        Assert.StartsWith("16.", version);
        var tables = await connection.ExecuteScalarAsync<long>(
            "SELECT COUNT(*) FROM information_schema.columns WHERE LOWER(table_name) IN ('incidents', 'tickets') AND LOWER(column_name) IN ('communityid', 'deletedat')");
        Assert.Equal(4, tables);
    }
}
