using System.Text.Json;
using TSQR.Support.Application.Queries;

namespace TSQR.Support.Tests;

public sealed class PublicIncidentDtoTests
{
    private static readonly IncidentDto Incident = new(
        Id: 17,
        OccurredOn: new DateTime(2026, 10, 3, 8, 30, 0, DateTimeKind.Utc),
        ServiceName: "Payments API",
        DurationMinutes: 95,
        DurationDisplay: 95,
        Status: "Resolved",
        StatusLabel: "Resolved",
        Description: "Payments were slow.",
        AssignedTeam: "Platform",
        Findings: "A database index was missing.",
        ResolvedAt: new DateTime(2026, 10, 3, 10, 5, 0, DateTimeKind.Utc));

    [Fact]
    public void PublicIncidentDto_has_no_AssignedTeam_or_Findings_property()
    {
        Assert.Null(typeof(PublicIncidentDto).GetProperty("AssignedTeam"));
        Assert.Null(typeof(PublicIncidentDto).GetProperty("Findings"));
    }

    [Fact]
    public void From_copies_the_public_fields()
    {
        var view = PublicIncidentDto.From(Incident);

        Assert.Equal(Incident.Id, view.Id);
        Assert.Equal(Incident.OccurredOn, view.OccurredOn);
        Assert.Equal(Incident.ServiceName, view.ServiceName);
        Assert.Equal(Incident.DurationMinutes, view.DurationMinutes);
        Assert.Equal(Incident.DurationDisplay, view.DurationDisplay);
        Assert.Equal(Incident.Status, view.Status);
        Assert.Equal(Incident.StatusLabel, view.StatusLabel);
        Assert.Equal(Incident.Description, view.Description);
        Assert.Equal(Incident.ResolvedAt, view.ResolvedAt);
    }

    [Fact]
    public void The_public_incident_view_has_no_internal_fields()
    {
        var view = PublicIncidentDto.From(Incident);

        Assert.Equal("Payments API", view.ServiceName);
        Assert.Equal("Resolved", view.Status);
        Assert.Equal("Payments were slow.", view.Description);
        Assert.Equal(Incident.OccurredOn, view.OccurredOn);
        Assert.Equal(Incident.ResolvedAt, view.ResolvedAt);

        var json = JsonSerializer.Serialize(view, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.DoesNotContain("findings", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("assignedTeam", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("A database index was missing.", json, StringComparison.Ordinal);
        Assert.DoesNotContain("Platform", json, StringComparison.Ordinal);
    }
}
