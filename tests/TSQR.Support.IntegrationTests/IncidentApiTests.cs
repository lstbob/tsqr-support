using TSQR.Support.Application.Queries;

namespace TSQR.Support.IntegrationTests;

[Collection(IntegrationCollection.Name)]
public sealed class IncidentApiTests(PostgresFixture fixture)
{
    [Fact]
    public async Task Support_staff_create_an_incident()
    {
        var communityId = PostgresFixture.NextCommunityId();
        var staff = fixture.StaffClient(communityId);
        var occurredOn = new DateTime(2026, 3, 14, 0, 0, 0, DateTimeKind.Utc);
        var serviceName = ApiData.UniqueName("Service");

        var id = await ApiData.CreateIncidentAsync(staff, occurredOn, serviceName);

        var incidents = await ApiData.GetAsync<List<IncidentDto>>(staff, "/api/uptime/incidents?page=1&pageSize=50");
        var incident = Assert.Single(incidents);
        Assert.Equal(id, incident.Id);
        Assert.Equal(serviceName, incident.ServiceName);
        Assert.Equal(ApiData.IncidentDurationMinutes, incident.DurationMinutes);
        Assert.Equal("Investigating", incident.Status);
        Assert.Equal(ApiData.IncidentDescription, incident.Description);
        Assert.Equal(ApiData.IncidentTeam, incident.AssignedTeam);
        Assert.Null(incident.Findings);
        Assert.Null(incident.ResolvedAt);
        Assert.Equal(occurredOn.Date, ApiData.AsUtc(incident.OccurredOn).Date);

        var otherCommunity = fixture.StaffClient(PostgresFixture.NextCommunityId());
        var others = await ApiData.GetAsync<List<IncidentDto>>(otherCommunity, "/api/uptime/incidents?page=1&pageSize=50");
        Assert.DoesNotContain(others, i => i.Id == id);
    }

    [Fact]
    public async Task The_incident_list_is_paginated_by_occurred_on_date()
    {
        var communityId = PostgresFixture.NextCommunityId();
        var staff = fixture.StaffClient(communityId);
        var jan1 = await ApiData.CreateIncidentAsync(staff, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), ApiData.UniqueName("Jan1"));
        var jan3 = await ApiData.CreateIncidentAsync(staff, new DateTime(2026, 1, 3, 0, 0, 0, DateTimeKind.Utc), ApiData.UniqueName("Jan3"));
        var jan2 = await ApiData.CreateIncidentAsync(staff, new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc), ApiData.UniqueName("Jan2"));

        var page1 = await ApiData.GetAsync<List<IncidentDto>>(staff, "/api/uptime/incidents?page=1&pageSize=2");
        var page2 = await ApiData.GetAsync<List<IncidentDto>>(staff, "/api/uptime/incidents?page=2&pageSize=2");

        Assert.Equal([jan3, jan2], page1.Select(i => i.Id));
        Assert.Equal([jan1], page2.Select(i => i.Id));
    }
}
