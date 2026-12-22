using TSQR.Common.Errors;
using TSQR.Support.Application.Commands;
using TSQR.Support.Application.Queries;
using TSQR.Support.Domain;

namespace TSQR.Support.Tests;

public class AddTicketCommentHandlerTests
{
    private static readonly DateTime ReportedAt = new(2026, 11, 12, 9, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Alice = Guid.NewGuid();
    private static readonly Guid Bob = Guid.NewGuid();

    [Fact]
    public async Task A_member_who_is_not_the_submitter_gets_TicketNotFound_and_nothing_is_saved()
    {
        var repository = new FakeTicketRepository { Ticket = PersistedTicket(Alice) };
        var handler = new AddTicketCommentHandler(repository, new RecordingDomainEventDispatcher());

        var result = await handler.ExecuteAsync(new AddTicketCommentCommand(17, "Me too", Bob, false, 3));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<NotFoundError>(result.Error);
        Assert.Equal("TicketNotFound", error.Code);
        Assert.Empty(repository.Updated);
        Assert.Equal(0, repository.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task A_ticket_of_another_community_gets_TicketNotFound()
    {
        var repository = new FakeTicketRepository { Ticket = PersistedTicket(Alice) };
        var handler = new AddTicketCommentHandler(repository, new RecordingDomainEventDispatcher());

        var result = await handler.ExecuteAsync(new AddTicketCommentCommand(17, "Hello", Bob, true, 4));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<NotFoundError>(result.Error);
        Assert.Equal("TicketNotFound", error.Code);
        Assert.Empty(repository.Updated);
        Assert.Equal(0, repository.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task A_missing_ticket_gets_TicketNotFound()
    {
        var repository = new FakeTicketRepository { Ticket = null };
        var handler = new AddTicketCommentHandler(repository, new RecordingDomainEventDispatcher());

        var result = await handler.ExecuteAsync(new AddTicketCommentCommand(99, "Hello", Bob, true, 3));

        var error = Assert.IsType<NotFoundError>(result.Error);
        Assert.Equal("TicketNotFound", error.Code);
        Assert.Equal(0, repository.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task A_blank_comment_is_rejected_without_saving()
    {
        var repository = new FakeTicketRepository { Ticket = PersistedTicket(Alice) };
        var handler = new AddTicketCommentHandler(repository, new RecordingDomainEventDispatcher());

        var result = await handler.ExecuteAsync(new AddTicketCommentCommand(17, "   ", Alice, false, 3));

        Assert.True(result.IsFailure);
        Assert.IsType<ValidationError>(result.Error);
        Assert.Empty(repository.Updated);
        Assert.Equal(0, repository.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task A_valid_comment_updates_and_saves_once()
    {
        var ticket = PersistedTicket(Alice);
        var repository = new FakeTicketRepository { Ticket = ticket };
        var handler = new AddTicketCommentHandler(repository, new RecordingDomainEventDispatcher());

        var result = await handler.ExecuteAsync(new AddTicketCommentCommand(17, " Any news? ", Alice, false, 3));

        Assert.True(result.IsSuccess);
        Assert.Single(repository.Updated);
        Assert.Equal(1, repository.UnitOfWork.SaveCount);
        Assert.Equal("Any news?", Assert.Single(ticket.PendingComments).Body);
    }

    private static Ticket PersistedTicket(Guid? submitter)
    {
        var result = Ticket.Create(
            "Subject", TicketCategory.BugReport, "Description", TicketPriority.Normal,
            "user@example.com", submitter, 3, ReportedAt);
        Assert.True(result.IsSuccess);
        var ticket = result.Value;
        ticket.SetAssignedId(new TicketId(17));
        ticket.ClearDomainEvents();
        return ticket;
    }
}

public class ListTicketCommentsHandlerTests
{
    [Theory]
    [InlineData(0, 500, 1, 200)]
    [InlineData(-3, 0, 1, 50)]
    [InlineData(2, 2, 2, 2)]
    public async Task Page_and_page_size_are_normalized(int page, int pageSize, int expectedPage, int expectedPageSize)
    {
        var queries = new RecordingCommentQueries();
        var handler = new ListTicketCommentsHandler(queries);

        var result = await handler.ExecuteAsync(new ListTicketCommentsQuery(
            17, 3, new TicketReader(null, true), page, pageSize));

        Assert.True(result.IsSuccess);
        Assert.Equal(1, queries.Calls);
        Assert.Equal(expectedPage, queries.LastPage);
        Assert.Equal(expectedPageSize, queries.LastPageSize);
        Assert.Equal(17, queries.LastTicketId);
        Assert.Equal(3, queries.LastCommunityId);
        Assert.Null(queries.LastSubmitterMemberId);
    }

    [Fact]
    public async Task A_member_reads_through_their_own_submitter_filter()
    {
        var member = Guid.NewGuid();
        var queries = new RecordingCommentQueries();
        var handler = new ListTicketCommentsHandler(queries);

        await handler.ExecuteAsync(new ListTicketCommentsQuery(17, 3, new TicketReader(member, false)));

        Assert.Equal(member, queries.LastSubmitterMemberId);
    }

    [Fact]
    public async Task A_reader_who_cannot_see_the_ticket_gets_TicketNotFound()
    {
        var queries = new RecordingCommentQueries();
        var handler = new ListTicketCommentsHandler(queries);

        var result = await handler.ExecuteAsync(new ListTicketCommentsQuery(17, 3, new TicketReader(null, false)));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<NotFoundError>(result.Error);
        Assert.Equal("TicketNotFound", error.Code);
        Assert.Equal(0, queries.Calls);
    }

    private sealed class RecordingCommentQueries : ISupportQueries
    {
        public int Calls { get; private set; }
        public int LastTicketId { get; private set; }
        public int LastCommunityId { get; private set; }
        public Guid? LastSubmitterMemberId { get; private set; }
        public int LastPage { get; private set; }
        public int LastPageSize { get; private set; }

        public Task<IReadOnlyList<TicketCommentRow>> ListTicketCommentsAsync(
            int ticketId,
            int communityId,
            Guid? submitterMemberId,
            int page = Pagination.DefaultPage,
            int pageSize = Pagination.DefaultPageSize,
            CancellationToken ct = default)
        {
            Calls++;
            LastTicketId = ticketId;
            LastCommunityId = communityId;
            LastSubmitterMemberId = submitterMemberId;
            LastPage = page;
            LastPageSize = pageSize;
            return Task.FromResult<IReadOnlyList<TicketCommentRow>>([]);
        }

        public Task<IReadOnlyList<AppRow>> ListAppsAsync(int page = Pagination.DefaultPage, int pageSize = Pagination.DefaultPageSize, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<AppRow>>([]);

        public Task<IReadOnlyList<ServiceStatusRow>> ListServiceStatusesAsync(int page = Pagination.DefaultPage, int pageSize = Pagination.DefaultPageSize, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<ServiceStatusRow>>([]);

        public Task<IReadOnlyList<IncidentRow>> ListIncidentsAsync(int communityId, int page = Pagination.DefaultPage, int pageSize = Pagination.DefaultPageSize, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<IncidentRow>>([]);

        public Task<IReadOnlyList<TicketListItemRow>> ListTicketsAsync(int? status, bool recent, int communityId, Guid? submitterMemberId, int page = Pagination.DefaultPage, int pageSize = Pagination.DefaultPageSize, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<TicketListItemRow>>([]);

        public Task<TicketDetailRow?> GetTicketAsync(int id, int communityId, Guid? submitterMemberId, CancellationToken ct = default) =>
            Task.FromResult<TicketDetailRow?>(null);

        public Task<IReadOnlyList<TeamMemberRow>> ListTeamAsync(int page = Pagination.DefaultPage, int pageSize = Pagination.DefaultPageSize, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<TeamMemberRow>>([]);

        public Task<IReadOnlyList<AboutContentRow>> GetAboutContentAsync(int page = Pagination.DefaultPage, int pageSize = Pagination.DefaultPageSize, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<AboutContentRow>>([]);
    }
}
