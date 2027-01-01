using TSQR.Common.Errors;
using TSQR.Support.Application.Commands;
using TSQR.Support.Domain;

namespace TSQR.Support.Tests;

public class SubmitTicketHandlerTests
{
    [Theory]
    [InlineData("", 1, "Description", 2, 1, "Subject")]
    [InlineData("Subject", 1, "  ", 2, 1, "Description")]
    [InlineData("Subject", 999, "Description", 2, 1, "Category")]
    [InlineData("Subject", 1, "Description", 999, 1, "Priority")]
    [InlineData("Subject", 1, "Description", 2, 0, "CommunityId")]
    public async Task ExecuteAsync_InvalidInput_ReturnsValidationError(
        string subject, int category, string description, int priority, int communityId, string expectedCode)
    {
        var repository = new FakeTicketRepository();
        var dispatcher = new RecordingDomainEventDispatcher();
        var handler = new SubmitTicketHandler(repository, dispatcher);

        var result = await handler.ExecuteAsync(new SubmitTicketCommand(
            subject, category, description, null, null, communityId, priority));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal(expectedCode, error.Code);
        Assert.Empty(repository.Added);
        Assert.Equal(0, repository.UnitOfWork.SaveCount);
        Assert.Empty(dispatcher.PostCommitEvents);
    }

    [Fact]
    public async Task ExecuteAsync_ValidInput_TrimsAndPersistsTicket()
    {
        var repository = new FakeTicketRepository { NextId = 42 };
        var dispatcher = new RecordingDomainEventDispatcher();
        var handler = new SubmitTicketHandler(repository, dispatcher);
        var memberId = Guid.NewGuid();

        var result = await handler.ExecuteAsync(new SubmitTicketCommand(
            "  Subject  ",
            (int)TicketCategory.BugReport,
            "  Description  ",
            " user@example.com ",
            memberId,
            7,
            (int)TicketPriority.High));

        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Value);
        var ticket = Assert.Single(repository.Added);
        Assert.Equal(42, ticket.Id.Value);
        Assert.Equal("Subject", ticket.Subject);
        Assert.Equal(TicketCategory.BugReport, ticket.Category);
        Assert.Equal("Description", ticket.Description);
        Assert.Equal(TicketPriority.High, ticket.Priority);
        Assert.Equal(TicketStatus.Open, ticket.Status);
        Assert.Equal("user@example.com", ticket.SubmitterEmail);
        Assert.Equal(memberId, ticket.SubmitterMemberId);
        Assert.Null(ticket.AssignedTo);
        Assert.Equal(7, ticket.CommunityId);
        Assert.Equal(1, repository.UnitOfWork.SaveCount);
        Assert.Empty(ticket.DomainEvents);

        var domainEvent = Assert.IsType<TicketCreatedDomainEvent>(
            Assert.Single(dispatcher.PostCommitEvents));
        Assert.Equal(new TicketId(42), domainEvent.TicketId);
        Assert.Equal("Subject", domainEvent.Subject);
        Assert.Equal(TicketPriority.High, domainEvent.Priority);
        Assert.Equal(7, domainEvent.CommunityId);
    }

    [Fact]
    public async Task ExecuteAsync_WithoutPriority_DefaultsToNormal()
    {
        var repository = new FakeTicketRepository();
        var handler = new SubmitTicketHandler(repository, new RecordingDomainEventDispatcher());

        var result = await handler.ExecuteAsync(new SubmitTicketCommand(
            "Subject", (int)TicketCategory.FeatureRequest, "Description", null, null, 1));

        Assert.True(result.IsSuccess);
        Assert.Equal(TicketPriority.Normal, Assert.Single(repository.Added).Priority);
    }

    [Fact]
    public async Task ExecuteAsync_ValidInput_DispatchesCreatedEventWithSavedId()
    {
        var repository = new FakeTicketRepository { NextId = 42 };
        var dispatcher = new RecordingDomainEventDispatcher();
        var handler = new SubmitTicketHandler(repository, dispatcher);

        var result = await handler.ExecuteAsync(new SubmitTicketCommand(
            "Subject", (int)TicketCategory.BugReport, "Description", null, null, 1));

        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Value);
        var domainEvent = Assert.IsType<TicketCreatedDomainEvent>(
            Assert.Single(dispatcher.PostCommitEvents));
        Assert.Equal(new TicketId(result.Value), domainEvent.TicketId);
        Assert.Equal(new TicketId(42), domainEvent.TicketId);
    }

    [Fact]
    public async Task ExecuteAsync_SaveFails_DispatchesNoCreatedEvent()
    {
        var repository = new FakeTicketRepository();
        repository.UnitOfWork.FailOnSave = true;
        var dispatcher = new RecordingDomainEventDispatcher();
        var handler = new SubmitTicketHandler(repository, dispatcher);

        await Record.ExceptionAsync(() => handler.ExecuteAsync(new SubmitTicketCommand(
            "Subject", (int)TicketCategory.BugReport, "Description", null, null, 1)));

        Assert.Empty(dispatcher.PostCommitEvents);
        Assert.Empty(dispatcher.InTransactionEvents);
    }
}
