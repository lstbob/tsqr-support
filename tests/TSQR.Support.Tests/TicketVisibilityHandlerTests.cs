using TSQR.Common.Errors;
using TSQR.Support.Application.Queries;
using TSQR.Support.Domain;

namespace TSQR.Support.Tests;

public sealed class TicketVisibilityHandlerTests
{
    private static readonly DateTime ReportedAt = new(2026, 11, 12, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task ListTicketsHandler_for_a_manager_forwards_no_submitter_filter()
    {
        var queries = new RecordingTicketQueries();
        var handler = new ListTicketsHandler(queries);

        await handler.ExecuteAsync(new ListTicketsQuery(null, false, 7, new TicketReader(Guid.NewGuid(), true)));

        Assert.Equal(1, queries.ListCalls);
        Assert.Equal(7, queries.LastCommunityId);
        Assert.Null(queries.LastSubmitterMemberId);
    }

    [Fact]
    public async Task ListTicketsHandler_for_a_manager_without_a_member_id_forwards_no_submitter_filter()
    {
        var queries = new RecordingTicketQueries();
        var handler = new ListTicketsHandler(queries);

        await handler.ExecuteAsync(new ListTicketsQuery(null, false, 7, new TicketReader(null, true)));

        Assert.Equal(1, queries.ListCalls);
        Assert.Null(queries.LastSubmitterMemberId);
    }

    [Fact]
    public async Task ListTicketsHandler_for_a_member_forwards_the_member_id()
    {
        var memberId = Guid.NewGuid();
        var queries = new RecordingTicketQueries
        {
            ListRows = [ListRow(11, "Alice's printer")],
        };
        var handler = new ListTicketsHandler(queries);

        var tickets = await handler.ExecuteAsync(
            new ListTicketsQuery(2, true, 7, new TicketReader(memberId, false), 2, 20));

        Assert.Equal(1, queries.ListCalls);
        Assert.Equal(memberId, queries.LastSubmitterMemberId);
        Assert.Equal(7, queries.LastCommunityId);
        Assert.Equal(2, queries.LastStatus);
        Assert.True(queries.LastRecent);
        Assert.Equal(2, queries.LastPage);
        Assert.Equal(20, queries.LastPageSize);
        var ticket = Assert.Single(tickets);
        Assert.Equal("Alice's printer", ticket.Subject);
    }

    [Fact]
    public async Task ListTicketsHandler_for_a_member_without_an_id_returns_empty_without_querying()
    {
        var queries = new RecordingTicketQueries
        {
            ListRows = [ListRow(11, "Somebody's ticket")],
        };
        var handler = new ListTicketsHandler(queries);

        var tickets = await handler.ExecuteAsync(new ListTicketsQuery(null, false, 7, new TicketReader(null, false)));

        Assert.Empty(tickets);
        Assert.Equal(0, queries.ListCalls);
    }

    [Fact]
    public async Task GetTicketHandler_for_a_manager_forwards_no_submitter_filter()
    {
        var queries = new RecordingTicketQueries { DetailRow = DetailRow(5, Guid.NewGuid()) };
        var handler = new GetTicketHandler(queries);

        var result = await handler.ExecuteAsync(new GetTicketQuery(5, 7, new TicketReader(Guid.NewGuid(), true)));

        Assert.True(result.IsSuccess);
        Assert.Equal(1, queries.GetCalls);
        Assert.Equal(5, queries.LastTicketId);
        Assert.Equal(7, queries.LastCommunityId);
        Assert.Null(queries.LastSubmitterMemberId);
    }

    [Fact]
    public async Task GetTicketHandler_for_a_member_forwards_the_member_id_and_returns_the_own_ticket()
    {
        var memberId = Guid.NewGuid();
        var queries = new RecordingTicketQueries { DetailRow = DetailRow(5, memberId) };
        var handler = new GetTicketHandler(queries);

        var result = await handler.ExecuteAsync(new GetTicketQuery(5, 7, new TicketReader(memberId, false)));

        Assert.True(result.IsSuccess);
        Assert.Equal(5, result.Value.Id);
        Assert.Equal(memberId, queries.LastSubmitterMemberId);
        Assert.Equal(7, queries.LastCommunityId);
    }

    [Fact]
    public async Task GetTicketHandler_for_a_member_forwards_the_member_id_and_returns_not_found_when_no_row()
    {
        var memberId = Guid.NewGuid();
        var queries = new RecordingTicketQueries { DetailRow = null };
        var handler = new GetTicketHandler(queries);

        var result = await handler.ExecuteAsync(new GetTicketQuery(5, 7, new TicketReader(memberId, false)));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<NotFoundError>(result.Error);
        Assert.Equal("TicketNotFound", error.Code);
        Assert.Equal(1, queries.GetCalls);
        Assert.Equal(memberId, queries.LastSubmitterMemberId);
    }

    [Fact]
    public async Task GetTicketHandler_for_a_member_without_an_id_returns_TicketNotFound_without_querying()
    {
        var queries = new RecordingTicketQueries { DetailRow = DetailRow(5, Guid.NewGuid()) };
        var handler = new GetTicketHandler(queries);

        var result = await handler.ExecuteAsync(new GetTicketQuery(5, 7, new TicketReader(null, false)));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<NotFoundError>(result.Error);
        Assert.Equal("TicketNotFound", error.Code);
        Assert.Equal(0, queries.GetCalls);
    }

    private static TicketListItemRow ListRow(int id, string subject) =>
        new(id, subject, (int)TicketCategory.BugReport, (int)TicketStatus.Open, (int)TicketPriority.Normal,
            "member@example.org", null, ReportedAt, null, null);

    private static TicketDetailRow DetailRow(int id, Guid submitterMemberId) =>
        new(id, "Subject", (int)TicketCategory.BugReport, (int)TicketStatus.Open, (int)TicketPriority.Normal,
            "member@example.org", submitterMemberId, null, ReportedAt, null, "Description", null);

    private sealed class RecordingTicketQueries : ISupportQueries
    {
        public IReadOnlyList<TicketListItemRow> ListRows { get; init; } = [];
        public TicketDetailRow? DetailRow { get; init; }

        public int ListCalls { get; private set; }
        public int GetCalls { get; private set; }
        public int? LastStatus { get; private set; }
        public bool LastRecent { get; private set; }
        public int? LastCommunityId { get; private set; }
        public int? LastTicketId { get; private set; }
        public Guid? LastSubmitterMemberId { get; private set; }
        public int LastPage { get; private set; }
        public int LastPageSize { get; private set; }

        public Task<IReadOnlyList<TicketListItemRow>> ListTicketsAsync(
            int? status,
            bool recent,
            int communityId,
            Guid? submitterMemberId,
            int page = Pagination.DefaultPage,
            int pageSize = Pagination.DefaultPageSize,
            CancellationToken ct = default)
        {
            ListCalls++;
            LastStatus = status;
            LastRecent = recent;
            LastCommunityId = communityId;
            LastSubmitterMemberId = submitterMemberId;
            LastPage = page;
            LastPageSize = pageSize;
            return Task.FromResult(ListRows);
        }

        public Task<TicketDetailRow?> GetTicketAsync(
            int id,
            int communityId,
            Guid? submitterMemberId,
            CancellationToken ct = default)
        {
            GetCalls++;
            LastTicketId = id;
            LastCommunityId = communityId;
            LastSubmitterMemberId = submitterMemberId;
            return Task.FromResult(DetailRow);
        }

        public Task<IReadOnlyList<TicketCommentRow>> ListTicketCommentsAsync(
            int ticketId,
            int communityId,
            Guid? submitterMemberId,
            int page = Pagination.DefaultPage,
            int pageSize = Pagination.DefaultPageSize,
            CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<TicketCommentRow>>([]);

        public Task<IReadOnlyList<AppRow>> ListAppsAsync(
            int page = Pagination.DefaultPage,
            int pageSize = Pagination.DefaultPageSize,
            CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<AppRow>>([]);

        public Task<IReadOnlyList<ServiceStatusRow>> ListServiceStatusesAsync(
            int page = Pagination.DefaultPage,
            int pageSize = Pagination.DefaultPageSize,
            CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<ServiceStatusRow>>([]);

        public Task<IReadOnlyList<IncidentRow>> ListIncidentsAsync(
            int communityId,
            int page = Pagination.DefaultPage,
            int pageSize = Pagination.DefaultPageSize,
            CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<IncidentRow>>([]);

        public Task<IReadOnlyList<TeamMemberRow>> ListTeamAsync(
            int page = Pagination.DefaultPage,
            int pageSize = Pagination.DefaultPageSize,
            CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<TeamMemberRow>>([]);

        public Task<IReadOnlyList<AboutContentRow>> GetAboutContentAsync(
            int page = Pagination.DefaultPage,
            int pageSize = Pagination.DefaultPageSize,
            CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<AboutContentRow>>([]);
    }
}
