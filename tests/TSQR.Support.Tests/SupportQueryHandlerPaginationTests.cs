using TSQR.Support.Application.Queries;
using TSQR.Support.Domain;

namespace TSQR.Support.Tests;

public sealed class SupportQueryHandlerPaginationTests
{
    [Fact]
    public async Task ListAppsHandler_NormalizesAndForwardsPaging()
    {
        var queries = new RecordingSupportQueries();
        var handler = new ListAppsHandler(queries);

        await handler.ExecuteAsync(new ListAppsQuery(0, 500));

        Assert.Equal(1, queries.LastPage);
        Assert.Equal(200, queries.LastPageSize);
    }

    [Fact]
    public async Task ListIncidentsHandler_ForwardsCommunityAndPaging()
    {
        var queries = new RecordingSupportQueries();
        var handler = new ListIncidentsHandler(queries);

        await handler.ExecuteAsync(new ListIncidentsQuery(4, 2, 25));

        Assert.Equal(4, queries.LastCommunityId);
        Assert.Equal(2, queries.LastPage);
        Assert.Equal(25, queries.LastPageSize);
    }

    [Fact]
    public async Task ListTicketsHandler_ForwardsFiltersAndPaging()
    {
        var queries = new RecordingSupportQueries();
        var handler = new ListTicketsHandler(queries);

        await handler.ExecuteAsync(new ListTicketsQuery(3, true, 4, new TicketReader(null, true), 3, 10));

        Assert.Equal(3, queries.LastStatus);
        Assert.True(queries.LastRecent);
        Assert.Equal(4, queries.LastCommunityId);
        Assert.Equal(3, queries.LastPage);
        Assert.Equal(10, queries.LastPageSize);
    }

    [Fact]
    public async Task ListTeamHandler_NormalizesAndForwardsPaging()
    {
        var queries = new RecordingSupportQueries();
        var handler = new ListTeamHandler(queries);

        await handler.ExecuteAsync(new ListTeamQuery(-1, -5));

        Assert.Equal(1, queries.LastPage);
        Assert.Equal(50, queries.LastPageSize);
    }

    [Fact]
    public async Task GetAboutContentHandler_ForwardsPaging()
    {
        var queries = new RecordingSupportQueries();
        var handler = new GetAboutContentHandler(queries);

        await handler.ExecuteAsync(new GetAboutContentQuery(2, 5));

        Assert.Equal(2, queries.LastPage);
        Assert.Equal(5, queries.LastPageSize);
    }

    private sealed class RecordingSupportQueries : ISupportQueries
    {
        public int LastPage { get; private set; }
        public int LastPageSize { get; private set; }
        public int LastCommunityId { get; private set; }
        public int? LastStatus { get; private set; }
        public bool LastRecent { get; private set; }

        public Task<IReadOnlyList<AppRow>> ListAppsAsync(
            int page = Pagination.DefaultPage,
            int pageSize = Pagination.DefaultPageSize,
            CancellationToken ct = default)
        {
            Record(page, pageSize);
            return Task.FromResult<IReadOnlyList<AppRow>>([]);
        }

        public Task<IReadOnlyList<ServiceStatusRow>> ListServiceStatusesAsync(
            int page = Pagination.DefaultPage,
            int pageSize = Pagination.DefaultPageSize,
            CancellationToken ct = default)
        {
            Record(page, pageSize);
            return Task.FromResult<IReadOnlyList<ServiceStatusRow>>([]);
        }

        public Task<IReadOnlyList<IncidentRow>> ListIncidentsAsync(
            int communityId,
            int page = Pagination.DefaultPage,
            int pageSize = Pagination.DefaultPageSize,
            CancellationToken ct = default)
        {
            LastCommunityId = communityId;
            Record(page, pageSize);
            return Task.FromResult<IReadOnlyList<IncidentRow>>([]);
        }

        public Task<IReadOnlyList<TicketListItemRow>> ListTicketsAsync(
            int? status,
            bool recent,
            int communityId,
            Guid? submitterMemberId,
            int page = Pagination.DefaultPage,
            int pageSize = Pagination.DefaultPageSize,
            CancellationToken ct = default)
        {
            LastStatus = status;
            LastRecent = recent;
            LastCommunityId = communityId;
            Record(page, pageSize);
            return Task.FromResult<IReadOnlyList<TicketListItemRow>>([]);
        }

        public Task<TicketDetailRow?> GetTicketAsync(
            int id,
            int communityId,
            Guid? submitterMemberId,
            CancellationToken ct = default) =>
            Task.FromResult<TicketDetailRow?>(null);

        public Task<IReadOnlyList<TeamMemberRow>> ListTeamAsync(
            int page = Pagination.DefaultPage,
            int pageSize = Pagination.DefaultPageSize,
            CancellationToken ct = default)
        {
            Record(page, pageSize);
            return Task.FromResult<IReadOnlyList<TeamMemberRow>>([]);
        }

        public Task<IReadOnlyList<AboutContentRow>> GetAboutContentAsync(
            int page = Pagination.DefaultPage,
            int pageSize = Pagination.DefaultPageSize,
            CancellationToken ct = default)
        {
            Record(page, pageSize);
            return Task.FromResult<IReadOnlyList<AboutContentRow>>([]);
        }

        public Task<IReadOnlyList<TicketCommentRow>> ListTicketCommentsAsync(
            int ticketId,
            int communityId,
            Guid? submitterMemberId,
            int page = Pagination.DefaultPage,
            int pageSize = Pagination.DefaultPageSize,
            CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<TicketCommentRow>>([]);

        private void Record(int page, int pageSize)
        {
            LastPage = page;
            LastPageSize = pageSize;
        }
    }
}
