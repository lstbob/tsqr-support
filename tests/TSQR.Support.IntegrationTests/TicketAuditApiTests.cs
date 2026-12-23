using System.Net;
using System.Net.Http.Json;
using Dapper;
using Npgsql;
using TSQR.Common.Authorization;

namespace TSQR.Support.IntegrationTests;

[Collection(IntegrationCollection.Name)]
public sealed class TicketAuditApiTests(PostgresFixture fixture)
{
    private sealed record AuditRow(
        string? ResolvedBy,
        DateTime? ResolvedAt,
        string? ClosedBy,
        DateTime? LastModifiedAt,
        string? LastModifiedBy);

    [Fact]
    public async Task Resolving_a_ticket_stores_the_staff_subject()
    {
        var communityId = PostgresFixture.NextCommunityId();
        var ticketId = await SubmitAsync(communityId);
        var staff = StaffFor(Guid.NewGuid(), communityId, out var subject);

        await PatchAsync(staff, ticketId, 2);
        await PatchAsync(staff, ticketId, 3);

        var row = await ReadAsync(ticketId);
        Assert.Equal(subject.ToString(), row.ResolvedBy);
        Assert.Equal(subject.ToString(), row.LastModifiedBy);
        Assert.NotNull(row.LastModifiedAt);
        Assert.Null(row.ClosedBy);
    }

    [Fact]
    public async Task Closing_a_ticket_stores_the_closing_staff_subject()
    {
        var communityId = PostgresFixture.NextCommunityId();
        var ticketId = await SubmitAsync(communityId);
        var first = StaffFor(Guid.NewGuid(), communityId, out var firstSubject);
        var second = StaffFor(Guid.NewGuid(), communityId, out var secondSubject);
        await PatchAsync(first, ticketId, 2);
        await PatchAsync(first, ticketId, 3);

        await PatchAsync(second, ticketId, 4);

        var row = await ReadAsync(ticketId);
        Assert.Equal(secondSubject.ToString(), row.ClosedBy);
        Assert.Equal(firstSubject.ToString(), row.ResolvedBy);
        Assert.Equal(secondSubject.ToString(), row.LastModifiedBy);
        Assert.NotNull(row.LastModifiedAt);
    }

    [Fact]
    public async Task Reopening_a_ticket_clears_ResolvedBy()
    {
        var communityId = PostgresFixture.NextCommunityId();
        var ticketId = await SubmitAsync(communityId);
        var first = StaffFor(Guid.NewGuid(), communityId, out _);
        var second = StaffFor(Guid.NewGuid(), communityId, out var secondSubject);
        await PatchAsync(first, ticketId, 2);
        await PatchAsync(first, ticketId, 3);

        await PatchAsync(second, ticketId, 2);

        var row = await ReadAsync(ticketId);
        Assert.Null(row.ResolvedBy);
        Assert.Null(row.ResolvedAt);
        Assert.Equal(secondSubject.ToString(), row.LastModifiedBy);
    }

    private async Task<int> SubmitAsync(int communityId) =>
        await ApiData.SubmitTicketAsync(fixture.MemberClient(communityId), ApiData.UniqueName("Audit ticket"));

    private HttpClient StaffFor(Guid seed, int communityId, out Guid subject)
    {
        subject = seed;
        return PostgresFixture.ClientWith(
            fixture.Factory,
            fixture.Tokens.CreateFor(seed, "staff@example.org", communityId, Permissions.SupportManage));
    }

    private static async Task PatchAsync(HttpClient client, int ticketId, int status)
    {
        var response = await client.PatchAsJsonAsync($"/api/tickets/{ticketId}", new { status, assignedTo = "Agent One" });
        await ApiData.AssertStatusAsync(HttpStatusCode.OK, response);
    }

    private async Task<AuditRow> ReadAsync(int ticketId)
    {
        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        return await connection.QuerySingleAsync<AuditRow>(
            """
            SELECT ResolvedBy, ResolvedAt, ClosedBy, LastModifiedAt, LastModifiedBy
            FROM Tickets WHERE Id = @ticketId
            """,
            new { ticketId });
    }
}
