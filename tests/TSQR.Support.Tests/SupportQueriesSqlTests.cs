using TSQR.Support.Domain;
using TSQR.Support.Infrastructure.Dapper;

namespace TSQR.Support.Tests;

public sealed class SupportQueriesSqlTests
{
    [Fact]
    public async Task ListTicketsAsync_adds_the_submitter_filter_only_when_given()
    {
        var memberId = Guid.NewGuid();
        var connection = new CapturingSqlConnection();
        var queries = new SupportQueries(new FakeSqlUnitOfWork(connection));

        await queries.ListTicketsAsync(null, false, 4, null, 1, 50);
        var unfilteredSql = connection.LastSql;

        await queries.ListTicketsAsync(null, false, 4, memberId, 1, 50);
        var filteredSql = connection.LastSql;

        Assert.DoesNotContain("SubmitterMemberId", unfilteredSql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("SubmitterMemberId = @SubmitterMemberId", filteredSql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("CommunityId = @CommunityId", filteredSql, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(memberId, ParameterValue(connection.LastParameters, "SubmitterMemberId"));
        Assert.Equal(4, ParameterValue(connection.LastParameters, "CommunityId"));
    }

    [Fact]
    public async Task GetTicketAsync_adds_the_submitter_filter_only_when_given()
    {
        var memberId = Guid.NewGuid();
        var connection = new CapturingSqlConnection();
        var queries = new SupportQueries(new FakeSqlUnitOfWork(connection));

        await queries.GetTicketAsync(9, 4, null);
        var unfilteredSql = connection.LastSql;
        Assert.Contains("SubmitterMemberId", unfilteredSql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("SubmitterMemberId = @SubmitterMemberId", unfilteredSql, StringComparison.OrdinalIgnoreCase);

        await queries.GetTicketAsync(9, 4, memberId);
        var filteredSql = connection.LastSql;

        Assert.Contains("SubmitterMemberId = @SubmitterMemberId", filteredSql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("CommunityId = @CommunityId", filteredSql, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(memberId, ParameterValue(connection.LastParameters, "SubmitterMemberId"));
        Assert.Equal(9, ParameterValue(connection.LastParameters, "Id"));
        Assert.Equal(4, ParameterValue(connection.LastParameters, "CommunityId"));
    }

    private static object? ParameterValue(object? parameters, string name)
    {
        Assert.NotNull(parameters);
        if (parameters is Dapper.DynamicParameters dynamicParameters)
            return dynamicParameters.Get<object?>(name);

        var property = parameters.GetType().GetProperty(name);
        Assert.True(property is not null, $"The query parameters have no \"{name}\" value.");
        return property.GetValue(parameters);
    }

    private sealed class FakeSqlUnitOfWork(ISqlConnection connection) : ISqlUnitOfWork
    {
        public ISqlConnection Connection { get; } = connection;

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(1);
    }

    private sealed class CapturingSqlConnection : ISqlConnection
    {
        public string LastSql { get; private set; } = string.Empty;
        public object? LastParameters { get; private set; }

        public Task<IEnumerable<T>> QueryAsync<T>(string sql, object? parameters = null)
        {
            Capture(sql, parameters);
            return Task.FromResult(Enumerable.Empty<T>());
        }

        public Task<T?> QuerySingleOrDefaultAsync<T>(string sql, object? parameters = null)
        {
            Capture(sql, parameters);
            return Task.FromResult(default(T?));
        }

        public Task<T> ExecuteScalarAsync<T>(string sql, object? parameters = null) =>
            throw new NotSupportedException();

        public Task<int> ExecuteAsync(string sql, object? parameters = null) =>
            throw new NotSupportedException();

        public T ExecuteScalar<T>(string sql, object? parameters = null) =>
            throw new NotSupportedException();

        public int Execute(string sql, object? parameters = null) =>
            throw new NotSupportedException();

        public void Dispose() { }

        private void Capture(string sql, object? parameters)
        {
            LastSql = sql;
            LastParameters = parameters;
        }
    }
}
