using TSQR.Common.Errors;
using TSQR.Support.Application.Commands;
using TSQR.Support.Domain;

namespace TSQR.Support.Tests;

public class SubmitContactHandlerTests
{
    [Theory]
    [InlineData("", "a@example.com", "Message", "Name")]
    [InlineData("Ada", " ", "Message", "Email")]
    [InlineData("Ada", "a@example.com", "  ", "Message")]
    public async Task ExecuteAsync_InvalidInput_ReturnsValidationError(
        string name, string email, string message, string expectedCode)
    {
        var tickets = new FakeTicketRepository();
        var messages = new FakeContactMessagesRepository();
        var handler = new SubmitContactHandler(tickets, messages, new RecordingDomainEventDispatcher());

        var result = await handler.ExecuteAsync(new SubmitContactCommand(name, email, message));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal(expectedCode, error.Code);
        Assert.Empty(tickets.Added);
        Assert.Empty(messages.Added);
        Assert.Equal(0, tickets.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task ExecuteAsync_ValidInput_CreatesTicketBeforeMessageAndSaves()
    {
        var tickets = new FakeTicketRepository { NextId = 10 };
        var messages = new FakeContactMessagesRepository { NextMessageId = 20 };
        var dispatcher = new RecordingDomainEventDispatcher();
        var handler = new SubmitContactHandler(tickets, messages, dispatcher);

        var result = await handler.ExecuteAsync(new SubmitContactCommand(
            "  Ada  ", " ada@example.com ", "  Hello  ", CommunityId: 6));

        Assert.True(result.IsSuccess);
        Assert.Equal(new ContactResult(20, 10), result.Value);

        var ticket = Assert.Single(tickets.Added);
        Assert.Equal(10, ticket.Id.Value);
        Assert.Equal("Contact from Ada", ticket.Subject);
        Assert.Equal(TicketCategory.GeneralInquiry, ticket.Category);
        Assert.Equal("Hello", ticket.Description);
        Assert.Equal(TicketPriority.Normal, ticket.Priority);
        Assert.Equal(TicketStatus.Open, ticket.Status);
        Assert.Equal("ada@example.com", ticket.SubmitterEmail);
        Assert.Null(ticket.SubmitterMemberId);
        Assert.Equal(6, ticket.CommunityId);

        var message = Assert.Single(messages.Added);
        Assert.Equal("Ada", message.Name);
        Assert.Equal("ada@example.com", message.Email);
        Assert.Equal("Hello", message.Message);
        Assert.Equal(10, message.TicketId.Value);

        Assert.Equal(1, tickets.UnitOfWork.SaveCount);
        var domainEvent = Assert.IsType<TicketCreatedDomainEvent>(
            Assert.Single(dispatcher.PostCommitEvents));
        Assert.Equal(new TicketId(10), domainEvent.TicketId);
        Assert.Equal(new TicketId(result.Value.TicketId), domainEvent.TicketId);
        Assert.Equal("Contact from Ada", domainEvent.Subject);
        Assert.Equal(6, domainEvent.CommunityId);
    }
}
