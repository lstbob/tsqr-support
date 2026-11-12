using TSQR.Common.Errors;
using TSQR.Support.Application.Commands;
using TSQR.Support.Domain;

namespace TSQR.Support.Tests;

public class IncidentCommandHandlerTests
{
    private static readonly DateTime OccurredOn = new(2026, 11, 10, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task CreateIncident_ValidInput_PersistsAndReturnsId()
    {
        var repository = new FakeIncidentRepository { NextId = 42 };
        var uow = new FakeUnitOfWork();
        var handler = new CreateIncidentHandler(repository, uow);

        var result = await handler.ExecuteAsync(new CreateIncidentCommand(
            OccurredOn,
            " Tool Library API ",
            90,
            " Elevated 5xx responses ",
            " Platform ",
            4));

        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Value);
        Assert.Equal(1, repository.AddCalls);
        Assert.Equal(1, uow.SaveCount);
        Assert.NotNull(repository.Incident);
        Assert.Equal(42, repository.Incident!.Id.Value);
        Assert.Equal(IncidentStatus.Investigating, repository.Incident.State);
        Assert.Equal("Tool Library API", repository.Incident.ServiceName);
    }

    [Fact]
    public async Task CreateIncident_InvalidInput_DoesNotPersist()
    {
        var repository = new FakeIncidentRepository();
        var uow = new FakeUnitOfWork();
        var handler = new CreateIncidentHandler(repository, uow);

        var result = await handler.ExecuteAsync(new CreateIncidentCommand(
            OccurredOn,
            "Service",
            10,
            "",
            "Team",
            4));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("Description", error.Code);
        Assert.Equal(0, repository.AddCalls);
        Assert.Equal(0, uow.SaveCount);
    }

    [Fact]
    public async Task EscalateIncident_NotFound_ReturnsNotFoundWithoutSaving()
    {
        var repository = new FakeIncidentRepository { Incident = null };
        var uow = new FakeUnitOfWork();
        var dispatcher = new RecordingDomainEventDispatcher();
        var handler = new EscalateIncidentHandler(repository, uow, dispatcher);

        var result = await handler.ExecuteAsync(new EscalateIncidentCommand(99, 4));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<NotFoundError>(result.Error);
        Assert.Equal("IncidentNotFound", error.Code);
        Assert.Equal(0, repository.UpdateCalls);
        Assert.Equal(0, uow.SaveCount);
        Assert.Empty(dispatcher.PostCommitEvents);
    }

    [Fact]
    public async Task EscalateIncident_Investigating_PersistsAndDispatchesEvent()
    {
        var incident = PersistedIncident();
        var repository = new FakeIncidentRepository { Incident = incident };
        var uow = new FakeUnitOfWork();
        var dispatcher = new RecordingDomainEventDispatcher();
        var handler = new EscalateIncidentHandler(repository, uow, dispatcher);

        var result = await handler.ExecuteAsync(new EscalateIncidentCommand(17, 3));

        Assert.True(result.IsSuccess);
        Assert.Equal(IncidentStatus.Ongoing, incident.State);
        Assert.Equal(1, repository.UpdateCalls);
        Assert.Equal(1, uow.SaveCount);
        Assert.Equal(3, repository.LastRequestedCommunityId);
        var domainEvent = Assert.IsType<IncidentEscalatedDomainEvent>(
            Assert.Single(dispatcher.PostCommitEvents));
        Assert.Equal(17, domainEvent.IncidentId.Value);
        Assert.Empty(incident.DomainEvents);
    }

    [Fact]
    public async Task UpdateIncidentFindings_ValidInput_PersistsFindings()
    {
        var incident = PersistedIncident();
        var repository = new FakeIncidentRepository { Incident = incident };
        var uow = new FakeUnitOfWork();
        var handler = new UpdateIncidentFindingsHandler(repository, uow);

        var result = await handler.ExecuteAsync(new UpdateIncidentFindingsCommand(
            17,
            "  Connection pool exhausted.  ",
            3));

        Assert.True(result.IsSuccess);
        Assert.Equal("Connection pool exhausted.", incident.Findings);
        Assert.Equal(1, repository.UpdateCalls);
        Assert.Equal(1, uow.SaveCount);
    }

    [Fact]
    public async Task UpdateIncidentFindings_Resolved_ReturnsValidationErrorWithoutSaving()
    {
        var incident = ResolvedIncident();
        var repository = new FakeIncidentRepository { Incident = incident };
        var uow = new FakeUnitOfWork();
        var handler = new UpdateIncidentFindingsHandler(repository, uow);

        var result = await handler.ExecuteAsync(new UpdateIncidentFindingsCommand(
            17,
            "Late finding",
            3));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("State", error.Code);
        Assert.Equal(0, repository.UpdateCalls);
        Assert.Equal(0, uow.SaveCount);
    }

    [Fact]
    public async Task ResolveIncident_Ongoing_PersistsAndDispatchesEvent()
    {
        var incident = OngoingIncident();
        var repository = new FakeIncidentRepository { Incident = incident };
        var uow = new FakeUnitOfWork();
        var dispatcher = new RecordingDomainEventDispatcher();
        var handler = new ResolveIncidentHandler(repository, uow, dispatcher);
        var resolvedAt = OccurredOn.AddHours(3);

        var result = await handler.ExecuteAsync(new ResolveIncidentCommand(17, resolvedAt, 3));

        Assert.True(result.IsSuccess);
        Assert.Equal(IncidentStatus.Resolved, incident.State);
        Assert.Equal(resolvedAt, incident.ResolvedAt);
        Assert.Equal(1, repository.UpdateCalls);
        Assert.Equal(1, uow.SaveCount);
        var domainEvent = Assert.IsType<IncidentResolvedDomainEvent>(
            Assert.Single(dispatcher.PostCommitEvents));
        Assert.Equal(17, domainEvent.IncidentId.Value);
        Assert.Equal(resolvedAt, domainEvent.ResolvedAt);
        Assert.Empty(incident.DomainEvents);
    }

    [Fact]
    public async Task ResolveIncident_BeforeEscalation_ReturnsValidationErrorWithoutSaving()
    {
        var incident = PersistedIncident();
        var repository = new FakeIncidentRepository { Incident = incident };
        var uow = new FakeUnitOfWork();
        var dispatcher = new RecordingDomainEventDispatcher();
        var handler = new ResolveIncidentHandler(repository, uow, dispatcher);

        var result = await handler.ExecuteAsync(new ResolveIncidentCommand(
            17,
            OccurredOn.AddHours(1),
            3));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("State", error.Code);
        Assert.Equal(0, repository.UpdateCalls);
        Assert.Equal(0, uow.SaveCount);
        Assert.Empty(dispatcher.PostCommitEvents);
    }

    [Fact]
    public async Task IncidentCommands_InvalidCommunity_ReturnValidationError()
    {
        var repository = new FakeIncidentRepository { Incident = PersistedIncident() };
        var uow = new FakeUnitOfWork();
        var dispatcher = new RecordingDomainEventDispatcher();

        var escalate = await new EscalateIncidentHandler(repository, uow, dispatcher)
            .ExecuteAsync(new EscalateIncidentCommand(17, 0));
        var findings = await new UpdateIncidentFindingsHandler(repository, uow)
            .ExecuteAsync(new UpdateIncidentFindingsCommand(17, "Finding", 0));
        var resolve = await new ResolveIncidentHandler(repository, uow, dispatcher)
            .ExecuteAsync(new ResolveIncidentCommand(17, OccurredOn.AddHours(1), 0));

        Assert.Equal("CommunityId", Assert.IsType<ValidationError>(escalate.Error).Code);
        Assert.Equal("CommunityId", Assert.IsType<ValidationError>(findings.Error).Code);
        Assert.Equal("CommunityId", Assert.IsType<ValidationError>(resolve.Error).Code);
        Assert.Equal(0, repository.UpdateCalls);
        Assert.Equal(0, uow.SaveCount);
    }

    private static Incident PersistedIncident()
    {
        var result = Incident.Create(
            OccurredOn,
            "Service",
            60,
            "Description",
            "Team",
            3);
        Assert.True(result.IsSuccess);
        result.Value.SetAssignedId(new IncidentId(17));
        return result.Value;
    }

    private static Incident OngoingIncident()
    {
        var incident = PersistedIncident();
        Assert.True(incident.Escalate().IsSuccess);
        incident.ClearDomainEvents();
        return incident;
    }

    private static Incident ResolvedIncident()
    {
        var incident = OngoingIncident();
        Assert.True(incident.Resolve(OccurredOn.AddHours(1)).IsSuccess);
        incident.ClearDomainEvents();
        return incident;
    }
}
