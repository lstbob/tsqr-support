using TSQR.Common.Errors;
using TSQR.Support.Application.Commands;
using TSQR.Support.Domain;

namespace TSQR.Support.Tests;

public class UpdateTicketStatusHandlerTests
{
    private static readonly DateTime ReportedAt = new(2026, 11, 12, 9, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(999, 1, "Status")]
    [InlineData(1, 0, "CommunityId")]
    public async Task ExecuteAsync_InvalidInput_ReturnsValidationError(
        int status, int communityId, string expectedCode)
    {
        var repository = new FakeTicketRepository();
        var handler = new UpdateTicketStatusHandler(repository, new RecordingDomainEventDispatcher());

        var result = await handler.ExecuteAsync(new UpdateTicketStatusCommand(
            Id: 1, Status: status, AssignedTo: null, CommunityId: communityId));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal(expectedCode, error.Code);
        Assert.Equal(0, repository.GetByIdCalls);
        Assert.Empty(repository.Updated);
        Assert.Equal(0, repository.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task ExecuteAsync_TicketNotFound_ReturnsNotFoundWithoutSaving()
    {
        var repository = new FakeTicketRepository { Ticket = null };
        var handler = new UpdateTicketStatusHandler(repository, new RecordingDomainEventDispatcher());

        var result = await handler.ExecuteAsync(new UpdateTicketStatusCommand(
            Id: 99, Status: (int)TicketStatus.Resolved, AssignedTo: "Ada", CommunityId: 3));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<NotFoundError>(result.Error);
        Assert.Equal("TicketNotFound", error.Code);
        Assert.Equal(1, repository.GetByIdCalls);
        Assert.Empty(repository.Updated);
        Assert.Equal(0, repository.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task ExecuteAsync_CommunityMismatch_ReturnsNotFound()
    {
        var repository = new FakeTicketRepository { Ticket = PersistedTicket(TicketStatus.Open) };
        var handler = new UpdateTicketStatusHandler(repository, new RecordingDomainEventDispatcher());

        var result = await handler.ExecuteAsync(new UpdateTicketStatusCommand(
            Id: 17, Status: (int)TicketStatus.InProgress, AssignedTo: "Grace", CommunityId: 4));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<NotFoundError>(result.Error);
        Assert.Equal("TicketNotFound", error.Code);
        Assert.Empty(repository.Updated);
        Assert.Equal(0, repository.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task ExecuteAsync_OpenToInProgress_AssignsAndSaves()
    {
        var ticket = PersistedTicket(TicketStatus.Open);
        var repository = new FakeTicketRepository { Ticket = ticket };
        var dispatcher = new RecordingDomainEventDispatcher();
        var handler = new UpdateTicketStatusHandler(repository, dispatcher);

        var result = await handler.ExecuteAsync(new UpdateTicketStatusCommand(
            Id: 17, Status: (int)TicketStatus.InProgress, AssignedTo: "  Grace  ", CommunityId: 3));

        Assert.True(result.IsSuccess);
        Assert.Equal(TicketStatus.InProgress, ticket.Status);
        Assert.Equal("Grace", ticket.AssignedTo);
        Assert.Single(repository.Updated);
        Assert.Equal(1, repository.UnitOfWork.SaveCount);
        var domainEvent = Assert.IsType<TicketAssignedDomainEvent>(
            Assert.Single(dispatcher.PostCommitEvents));
        Assert.Equal("Grace", domainEvent.AssignedTo);
    }

    [Fact]
    public async Task ExecuteAsync_InProgressToResolved_ResolvesAndSaves()
    {
        var ticket = PersistedTicket(TicketStatus.InProgress);
        var repository = new FakeTicketRepository { Ticket = ticket };
        var dispatcher = new RecordingDomainEventDispatcher();
        var handler = new UpdateTicketStatusHandler(repository, dispatcher);

        var result = await handler.ExecuteAsync(new UpdateTicketStatusCommand(
            Id: 17, Status: (int)TicketStatus.Resolved, AssignedTo: null, CommunityId: 3));

        Assert.True(result.IsSuccess);
        Assert.Equal(TicketStatus.Resolved, ticket.Status);
        Assert.NotNull(ticket.ResolvedAt);
        Assert.Single(repository.Updated);
        Assert.Equal(1, repository.UnitOfWork.SaveCount);
        var domainEvent = Assert.IsType<TicketResolvedDomainEvent>(
            Assert.Single(dispatcher.PostCommitEvents));
        Assert.Equal(ticket.ResolvedAt, domainEvent.ResolvedAt);
    }

    [Fact]
    public async Task ExecuteAsync_ResolvedToOpen_ReopensAndSaves()
    {
        var ticket = PersistedTicket(TicketStatus.Resolved);
        var repository = new FakeTicketRepository { Ticket = ticket };
        var dispatcher = new RecordingDomainEventDispatcher();
        var handler = new UpdateTicketStatusHandler(repository, dispatcher);

        var result = await handler.ExecuteAsync(new UpdateTicketStatusCommand(
            Id: 17, Status: (int)TicketStatus.Open, AssignedTo: null, CommunityId: 3));

        Assert.True(result.IsSuccess);
        Assert.Equal(TicketStatus.InProgress, ticket.Status);
        Assert.Null(ticket.ResolvedAt);
        Assert.Single(repository.Updated);
        Assert.Equal(1, repository.UnitOfWork.SaveCount);
        Assert.IsType<TicketReopenedDomainEvent>(Assert.Single(dispatcher.PostCommitEvents));
    }

    [Fact]
    public async Task ExecuteAsync_ResolvedToInProgress_ReopensAndReassigns()
    {
        var ticket = PersistedTicket(TicketStatus.Resolved);
        var repository = new FakeTicketRepository { Ticket = ticket };
        var dispatcher = new RecordingDomainEventDispatcher();
        var handler = new UpdateTicketStatusHandler(repository, dispatcher);

        var result = await handler.ExecuteAsync(new UpdateTicketStatusCommand(
            Id: 17, Status: (int)TicketStatus.InProgress, AssignedTo: "Grace", CommunityId: 3));

        Assert.True(result.IsSuccess);
        Assert.Equal(TicketStatus.InProgress, ticket.Status);
        Assert.Equal("Grace", ticket.AssignedTo);
        Assert.Null(ticket.ResolvedAt);
        Assert.Equal(2, dispatcher.PostCommitEvents.Count);
        Assert.Contains(dispatcher.PostCommitEvents, e => e is TicketReopenedDomainEvent);
        Assert.Contains(dispatcher.PostCommitEvents, e => e is TicketAssignedDomainEvent);
    }

    [Fact]
    public async Task ExecuteAsync_ResolvedToClosed_ClosesAndSaves()
    {
        var ticket = PersistedTicket(TicketStatus.Resolved);
        var repository = new FakeTicketRepository { Ticket = ticket };
        var dispatcher = new RecordingDomainEventDispatcher();
        var handler = new UpdateTicketStatusHandler(repository, dispatcher);

        var result = await handler.ExecuteAsync(new UpdateTicketStatusCommand(
            Id: 17, Status: (int)TicketStatus.Closed, AssignedTo: null, CommunityId: 3));

        Assert.True(result.IsSuccess);
        Assert.Equal(TicketStatus.Closed, ticket.Status);
        Assert.Single(repository.Updated);
        Assert.Equal(1, repository.UnitOfWork.SaveCount);
        Assert.IsType<TicketClosedDomainEvent>(Assert.Single(dispatcher.PostCommitEvents));
    }

    [Fact]
    public async Task ExecuteAsync_ClosedToOpen_ReturnsValidationErrorWithoutSaving()
    {
        var ticket = PersistedTicket(TicketStatus.Closed);
        var repository = new FakeTicketRepository { Ticket = ticket };
        var handler = new UpdateTicketStatusHandler(repository, new RecordingDomainEventDispatcher());

        var result = await handler.ExecuteAsync(new UpdateTicketStatusCommand(
            Id: 17, Status: (int)TicketStatus.Open, AssignedTo: null, CommunityId: 3));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("Status", error.Code);
        Assert.Equal(TicketStatus.Closed, ticket.Status);
        Assert.Empty(repository.Updated);
        Assert.Equal(0, repository.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task ExecuteAsync_OpenToResolved_ReturnsValidationErrorWithoutSaving()
    {
        var ticket = PersistedTicket(TicketStatus.Open);
        var repository = new FakeTicketRepository { Ticket = ticket };
        var handler = new UpdateTicketStatusHandler(repository, new RecordingDomainEventDispatcher());

        var result = await handler.ExecuteAsync(new UpdateTicketStatusCommand(
            Id: 17, Status: (int)TicketStatus.Resolved, AssignedTo: null, CommunityId: 3));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("Status", error.Code);
        Assert.Equal(TicketStatus.Open, ticket.Status);
        Assert.Empty(repository.Updated);
        Assert.Equal(0, repository.UnitOfWork.SaveCount);
    }

    private static Ticket PersistedTicket(TicketStatus status)
    {
        var result = Ticket.Create(
            "Subject",
            TicketCategory.BugReport,
            "Description",
            TicketPriority.Normal,
            "user@example.com",
            submitterMemberId: null,
            3,
            ReportedAt);
        Assert.True(result.IsSuccess);
        var ticket = result.Value;
        ticket.SetAssignedId(new TicketId(17));

        if (status is TicketStatus.InProgress or TicketStatus.Resolved or TicketStatus.Closed)
            Assert.True(ticket.Assign("Ada").IsSuccess);
        if (status is TicketStatus.Resolved or TicketStatus.Closed)
            Assert.True(ticket.Resolve(ReportedAt.AddHours(1)).IsSuccess);
        if (status is TicketStatus.Closed)
            Assert.True(ticket.Close().IsSuccess);

        ticket.ClearDomainEvents();
        return ticket;
    }
}
