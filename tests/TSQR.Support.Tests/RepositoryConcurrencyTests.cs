using TSQR.Support.Domain;
using TSQR.Support.Infrastructure.Dapper;

namespace TSQR.Support.Tests;

public sealed class RepositoryConcurrencyTests
{
    [Fact]
    public void TicketUpdate_WhenRowVersionIsStale_ThrowsConcurrencyConflict()
    {
        var connection = new FakeSqlConnection { ScalarResult = 0 };
        var repository = new TicketRepository(new FakeSqlUnitOfWork(connection));
        var ticket = NewTicket();

        var exception = Assert.Throws<ConcurrencyConflictException>(() => repository.Update(ticket));

        Assert.Equal("Tickets", exception.EntityName);
    }

    [Fact]
    public void TicketUpdate_WhenRowVersionMatches_RefreshesVersion()
    {
        var connection = new FakeSqlConnection { ScalarResult = 99 };
        var repository = new TicketRepository(new FakeSqlUnitOfWork(connection));
        var ticket = NewTicket();

        repository.Update(ticket);

        Assert.Equal(99, ticket.RowVersion);
    }

    [Fact]
    public void TicketDelete_WhenRowVersionIsStale_ThrowsConcurrencyConflict()
    {
        var connection = new FakeSqlConnection { ExecuteResult = 0 };
        var repository = new TicketRepository(new FakeSqlUnitOfWork(connection));
        var ticket = NewTicket();

        var exception = Assert.Throws<ConcurrencyConflictException>(() => repository.Delete(ticket));

        Assert.Equal("Tickets", exception.EntityName);
        Assert.Equal(1, connection.ExecuteCalls);
        Assert.Contains("DeletedAt", connection.LastSql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void TicketDelete_WhenRowVersionMatches_SoftDeletesOnlyTheTicket()
    {
        var connection = new FakeSqlConnection { ExecuteResult = 1 };
        var repository = new TicketRepository(new FakeSqlUnitOfWork(connection));
        var ticket = NewTicket();

        repository.Delete(ticket);

        Assert.Equal(1, connection.ExecuteCalls);
        Assert.Contains("DeletedAt", connection.LastSql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("ContactMessages", connection.LastSql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task IncidentUpdate_WhenRowVersionIsStale_ThrowsConcurrencyConflict()
    {
        var connection = new FakeSqlConnection { ScalarResult = 0 };
        var repository = new IncidentRepository(new FakeSqlUnitOfWork(connection));
        var incident = NewIncident();

        var exception = await Assert.ThrowsAsync<ConcurrencyConflictException>(
            () => repository.UpdateAsync(incident));

        Assert.Equal("Incidents", exception.EntityName);
    }

    [Fact]
    public async Task IncidentUpdate_WhenRowVersionMatches_RefreshesVersion()
    {
        var connection = new FakeSqlConnection { ScalarResult = 101 };
        var repository = new IncidentRepository(new FakeSqlUnitOfWork(connection));
        var incident = NewIncident();

        await repository.UpdateAsync(incident);

        Assert.Equal(101, incident.RowVersion);
    }

    private static Ticket NewTicket()
    {
        var result = Ticket.Create(
            "Subject",
            TicketCategory.BugReport,
            "Description",
            TicketPriority.Normal,
            "user@example.com",
            submitterMemberId: null,
            communityId: 4);
        Assert.True(result.IsSuccess);

        var ticket = result.Value;
        ticket.SetAssignedId(new TicketId(5));
        ticket.SetRowVersion(42);
        return ticket;
    }

    private static Incident NewIncident()
    {
        var result = Incident.Create(
            DateTime.UtcNow.AddHours(-1),
            "Support API",
            15,
            "Description",
            "Platform",
            communityId: 4);
        Assert.True(result.IsSuccess);

        var incident = result.Value;
        incident.SetAssignedId(new IncidentId(7));
        incident.SetRowVersion(42);
        return incident;
    }

    private sealed class FakeSqlUnitOfWork(ISqlConnection connection) : ISqlUnitOfWork
    {
        public ISqlConnection Connection { get; } = connection;

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(1);
    }

    private sealed class FakeSqlConnection : ISqlConnection
    {
        public long ScalarResult { get; set; }
        public int ExecuteResult { get; set; } = 1;
        public int ExecuteCalls { get; private set; }
        public string LastSql { get; private set; } = string.Empty;

        public Task<IEnumerable<T>> QueryAsync<T>(string sql, object? parameters = null) =>
            Task.FromResult(Enumerable.Empty<T>());

        public Task<T?> QuerySingleOrDefaultAsync<T>(string sql, object? parameters = null) =>
            Task.FromResult(default(T?));

        public Task<T> ExecuteScalarAsync<T>(string sql, object? parameters = null) =>
            Task.FromResult((T)(object)ScalarResult);

        public Task<int> ExecuteAsync(string sql, object? parameters = null) =>
            Task.FromResult(ExecuteResult);

        public T ExecuteScalar<T>(string sql, object? parameters = null) =>
            (T)(object)ScalarResult;

        public int Execute(string sql, object? parameters = null)
        {
            ExecuteCalls++;
            LastSql = sql;
            return ExecuteResult;
        }

        public void Dispose() { }
    }
}
