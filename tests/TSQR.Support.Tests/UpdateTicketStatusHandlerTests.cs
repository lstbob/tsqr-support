using TSQR.Common.Errors;
using TSQR.Support.Application.Commands;
using TSQR.Support.Domain;

namespace TSQR.Support.Tests;

public class UpdateTicketStatusHandlerTests
{
    [Theory]
    [InlineData(999, 1, "Status")]
    [InlineData(1, 0, "CommunityId")]
    public async Task ExecuteAsync_InvalidInput_ReturnsValidationError(
        int status, int communityId, string expectedCode)
    {
        var repository = new FakeTicketsRepository();
        var handler = new UpdateTicketStatusHandler(repository, repository.UnitOfWork);

        var result = await handler.ExecuteAsync(new UpdateTicketStatusCommand(
            Id: 1, Status: status, AssignedTo: null, CommunityId: communityId));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal(expectedCode, error.Code);
        Assert.Equal(0, repository.UpdateTicketStatusCalls);
        Assert.Equal(0, repository.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task ExecuteAsync_TicketNotFound_ReturnsNotFoundWithoutSaving()
    {
        var repository = new FakeTicketsRepository { UpdateResult = false };
        var handler = new UpdateTicketStatusHandler(repository, repository.UnitOfWork);

        var result = await handler.ExecuteAsync(new UpdateTicketStatusCommand(
            Id: 99, Status: (int)TicketStatus.Resolved, AssignedTo: "Ada", CommunityId: 3));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<NotFoundError>(result.Error);
        Assert.Equal("TicketNotFound", error.Code);
        Assert.Equal(1, repository.UpdateTicketStatusCalls);
        Assert.Equal(0, repository.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task ExecuteAsync_TicketUpdated_ForwardsFieldsAndSaves()
    {
        var repository = new FakeTicketsRepository { UpdateResult = true };
        var handler = new UpdateTicketStatusHandler(repository, repository.UnitOfWork);

        var result = await handler.ExecuteAsync(new UpdateTicketStatusCommand(
            Id: 12, Status: (int)TicketStatus.InProgress, AssignedTo: "Grace", CommunityId: 4));

        Assert.True(result.IsSuccess);
        Assert.Equal(12, repository.LastUpdateId);
        Assert.Equal((int)TicketStatus.InProgress, repository.LastUpdateStatus);
        Assert.Equal("Grace", repository.LastUpdateAssignedTo);
        Assert.Equal(4, repository.LastUpdateCommunityId);
        Assert.Equal(1, repository.UpdateTicketStatusCalls);
        Assert.Equal(1, repository.UnitOfWork.SaveCount);
    }
}
