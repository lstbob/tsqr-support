using TSQR.Common.Errors;
using TSQR.Support.Domain;

namespace TSQR.Support.Tests;

public class IncidentAggregateTests
{
    private static readonly DateTime OccurredOn = new(2026, 11, 10, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_ValidInput_StartsInvestigating()
    {
        var result = Incident.Create(
            OccurredOn,
            " Tool Library API ",
            90,
            " Elevated 5xx responses ",
            " Platform ",
            4);

        Assert.True(result.IsSuccess);
        var incident = result.Value;
        Assert.Equal(IncidentStatus.Investigating, incident.State);
        Assert.Equal(OccurredOn, incident.OccurredOn);
        Assert.Equal("Tool Library API", incident.ServiceName);
        Assert.Equal(90, incident.DurationMinutes);
        Assert.Equal("Elevated 5xx responses", incident.Description);
        Assert.Equal("Platform", incident.AssignedTeam);
        Assert.Null(incident.Findings);
        Assert.Null(incident.ResolvedAt);
        Assert.Equal(4, incident.CommunityId);
        Assert.Empty(incident.DomainEvents);
    }

    [Theory]
    [InlineData("", "Description", "Team", 1, 1, "ServiceName")]
    [InlineData("Service", "", "Team", 1, 1, "Description")]
    [InlineData("Service", "Description", "", 1, 1, "AssignedTeam")]
    [InlineData("Service", "Description", "Team", -1, 1, "DurationMinutes")]
    [InlineData("Service", "Description", "Team", 1, 0, "CommunityId")]
    public void Create_InvalidInput_ReturnsValidationError(
        string serviceName,
        string description,
        string assignedTeam,
        int durationMinutes,
        int communityId,
        string expectedCode)
    {
        var result = Incident.Create(
            OccurredOn,
            serviceName,
            durationMinutes,
            description,
            assignedTeam,
            communityId);

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal(expectedCode, error.Code);
    }

    [Fact]
    public void Create_MissingOccurredOn_ReturnsValidationError()
    {
        var result = Incident.Create(
            default,
            "Service",
            1,
            "Description",
            "Team",
            1);

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("OccurredOn", error.Code);
    }

    [Fact]
    public void Escalate_FromInvestigating_MovesToOngoingAndRaisesEvent()
    {
        var incident = PersistedIncident();

        var result = incident.Escalate();

        Assert.True(result.IsSuccess);
        Assert.Equal(IncidentStatus.Ongoing, incident.State);
        var domainEvent = Assert.IsType<IncidentEscalatedDomainEvent>(
            Assert.Single(incident.DomainEvents));
        Assert.Equal(17, domainEvent.IncidentId.Value);
        Assert.Equal("Service", domainEvent.ServiceName);
        Assert.Equal("Team", domainEvent.AssignedTeam);
        Assert.Equal(3, domainEvent.CommunityId);
    }

    [Fact]
    public void Escalate_WhenAlreadyOngoing_ReturnsValidationError()
    {
        var incident = PersistedIncident();
        Assert.True(incident.Escalate().IsSuccess);

        var result = incident.Escalate();

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("State", error.Code);
        Assert.Single(incident.DomainEvents);
    }

    [Fact]
    public void UpdateFindings_BeforeResolution_StoresTrimmedFindings()
    {
        var incident = PersistedIncident();

        var result = incident.UpdateFindings("  Database connection pool exhausted.  ");

        Assert.True(result.IsSuccess);
        Assert.Equal("Database connection pool exhausted.", incident.Findings);
        Assert.Empty(incident.DomainEvents);
    }

    [Fact]
    public void UpdateFindings_WhenResolved_ReturnsValidationError()
    {
        var incident = ResolvedIncident();

        var result = incident.UpdateFindings("Late finding");

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("State", error.Code);
    }

    [Fact]
    public void UpdateFindings_Blank_ReturnsValidationError()
    {
        var incident = PersistedIncident();

        var result = incident.UpdateFindings("  ");

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("Findings", error.Code);
        Assert.Null(incident.Findings);
    }

    [Fact]
    public void Resolve_FromOngoing_MovesToResolvedAndRaisesEvent()
    {
        var incident = PersistedIncident();
        Assert.True(incident.Escalate().IsSuccess);
        var resolvedAt = OccurredOn.AddHours(2);

        var result = incident.Resolve(resolvedAt);

        Assert.True(result.IsSuccess);
        Assert.Equal(IncidentStatus.Resolved, incident.State);
        Assert.Equal(resolvedAt, incident.ResolvedAt);
        var domainEvent = Assert.IsType<IncidentResolvedDomainEvent>(
            incident.DomainEvents.Single(e => e is IncidentResolvedDomainEvent));
        Assert.Equal(17, domainEvent.IncidentId.Value);
        Assert.Equal("Service", domainEvent.ServiceName);
        Assert.Equal(resolvedAt, domainEvent.ResolvedAt);
        Assert.Equal(3, domainEvent.CommunityId);
    }

    [Fact]
    public void Resolve_BeforeEscalation_ReturnsValidationError()
    {
        var incident = PersistedIncident();

        var result = incident.Resolve(OccurredOn.AddHours(1));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("State", error.Code);
        Assert.Equal(IncidentStatus.Investigating, incident.State);
    }

    [Fact]
    public void Resolve_PrecedesOccurredOn_ReturnsValidationError()
    {
        var incident = PersistedIncident();
        Assert.True(incident.Escalate().IsSuccess);

        var result = incident.Resolve(OccurredOn.AddMinutes(-1));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("ResolvedAt", error.Code);
        Assert.Equal(IncidentStatus.Ongoing, incident.State);
    }

    [Fact]
    public void Rehydrate_RestoresPersistedStateWithoutDomainEvents()
    {
        var incident = Incident.Rehydrate(
            9,
            OccurredOn,
            "Service",
            30,
            IncidentStatus.Ongoing,
            "Description",
            "Team",
            "Findings",
            OccurredOn.AddMinutes(20),
            3);

        Assert.Equal(9, incident.Id.Value);
        Assert.Equal(IncidentStatus.Ongoing, incident.State);
        Assert.Equal("Description", incident.Description);
        Assert.Equal("Team", incident.AssignedTeam);
        Assert.Equal("Findings", incident.Findings);
        Assert.Equal(OccurredOn.AddMinutes(20), incident.ResolvedAt);
        Assert.Empty(incident.DomainEvents);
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

    private static Incident ResolvedIncident()
    {
        var incident = PersistedIncident();
        Assert.True(incident.Escalate().IsSuccess);
        Assert.True(incident.Resolve(OccurredOn.AddHours(1)).IsSuccess);
        return incident;
    }
}
