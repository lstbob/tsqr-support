using TSQR.Common.Errors;
using TSQR.Support.Application.Commands;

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
        var repository = new FakeTicketsRepository();
        var handler = new SubmitContactHandler(repository, repository.UnitOfWork);

        var result = await handler.ExecuteAsync(new SubmitContactCommand(name, email, message));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal(expectedCode, error.Code);
        Assert.Empty(repository.Calls);
        Assert.Equal(0, repository.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task ExecuteAsync_ValidInput_CreatesTicketBeforeMessageAndSaves()
    {
        var repository = new FakeTicketsRepository { NextTicketId = 10, NextMessageId = 20 };
        var handler = new SubmitContactHandler(repository, repository.UnitOfWork);

        var result = await handler.ExecuteAsync(new SubmitContactCommand(
            "Ada", " ada@example.com ", "  Hello  ", CommunityId: 6));

        Assert.True(result.IsSuccess);
        Assert.Equal(new ContactResult(20, 10), result.Value);
        Assert.Equal(
            [nameof(FakeTicketsRepository.CreateGeneralTicketFromContactAsync),
             nameof(FakeTicketsRepository.CreateContactMessageAsync)],
            repository.Calls);
        Assert.Equal("Contact from Ada", repository.LastTicketSubject);
        Assert.Equal("Hello", repository.LastTicketDescription);
        Assert.Equal("ada@example.com", repository.LastTicketEmail);
        Assert.Equal(6, repository.LastTicketCommunityId);
        Assert.Equal("Ada", repository.LastMessageName);
        Assert.Equal(" ada@example.com ", repository.LastMessageEmail);
        Assert.Equal("  Hello  ", repository.LastMessageBody);
        Assert.Equal(10, repository.LastMessageLinkedTicketId);
        Assert.Equal(1, repository.UnitOfWork.SaveCount);
    }
}
