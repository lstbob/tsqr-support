using TSQR.Common.Errors;
using TSQR.Support.Application.Commands;
using TSQR.Support.Domain;

namespace TSQR.Support.Tests;

public class SubmitTicketHandlerTests
{
    [Theory]
    [InlineData("", 1, "Description", 1, "Subject")]
    [InlineData("Subject", 1, "  ", 1, "Description")]
    [InlineData("Subject", 999, "Description", 1, "Category")]
    [InlineData("Subject", 1, "Description", 0, "CommunityId")]
    public async Task ExecuteAsync_InvalidInput_ReturnsValidationError(
        string subject, int category, string description, int communityId, string expectedCode)
    {
        var repository = new FakeTicketsRepository();
        var handler = new SubmitTicketHandler(repository, repository.UnitOfWork);

        var result = await handler.ExecuteAsync(new SubmitTicketCommand(
            subject, category, description, null, null, communityId));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal(expectedCode, error.Code);
        Assert.Equal(0, repository.CreateTicketCalls);
        Assert.Equal(0, repository.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task ExecuteAsync_ValidInput_TrimsAndPersistsTicket()
    {
        var repository = new FakeTicketsRepository { NextTicketId = 42 };
        var handler = new SubmitTicketHandler(repository, repository.UnitOfWork);
        var memberId = Guid.NewGuid();

        var result = await handler.ExecuteAsync(new SubmitTicketCommand(
            "  Subject  ",
            (int)TicketCategory.BugReport,
            "  Description  ",
            " user@example.com ",
            memberId,
            7));

        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Value);
        Assert.Equal("Subject", repository.LastTicketSubject);
        Assert.Equal((int)TicketCategory.BugReport, repository.LastTicketCategory);
        Assert.Equal("Description", repository.LastTicketDescription);
        Assert.Equal(" user@example.com ", repository.LastTicketEmail);
        Assert.Equal(memberId, repository.LastTicketMemberId);
        Assert.Null(repository.LastTicketAssignedTo);
        Assert.Equal(7, repository.LastTicketCommunityId);
        Assert.Equal(1, repository.CreateTicketCalls);
        Assert.Equal(1, repository.UnitOfWork.SaveCount);
    }
}
