using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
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

    [Fact]
    public async Task A_member_sees_incidents_without_internal_details()
    {
        var communityId = PostgresFixture.NextCommunityId();
        var id = await CreateIncidentWithFindingsAsync(fixture.StaffClient(communityId));

        var response = await fixture.MemberClient(communityId).GetAsync("/api/uptime/incidents?page=1&pageSize=50");

        await ApiData.AssertStatusAsync(HttpStatusCode.OK, response);
        var body = await response.Content.ReadAsStringAsync();
        var incident = FindIncident(body, id);
        Assert.False(incident.TryGetProperty("findings", out _), $"The member view shows findings: {body}");
        Assert.False(incident.TryGetProperty("assignedTeam", out _), $"The member view shows the assigned team: {body}");
        Assert.DoesNotContain(Findings, body, StringComparison.Ordinal);
        Assert.Equal(ApiData.IncidentDescription, incident.GetProperty("description").GetString());
        Assert.Equal("Investigating", incident.GetProperty("status").GetString());
        Assert.True(incident.TryGetProperty("serviceName", out _));
        Assert.True(incident.TryGetProperty("occurredOn", out _));
    }

    [Fact]
    public async Task Support_staff_see_incidents_with_internal_details()
    {
        var communityId = PostgresFixture.NextCommunityId();
        var staff = fixture.StaffClient(communityId);
        var id = await CreateIncidentWithFindingsAsync(staff);

        var response = await staff.GetAsync("/api/uptime/incidents?page=1&pageSize=50");

        await ApiData.AssertStatusAsync(HttpStatusCode.OK, response);
        var incident = FindIncident(await response.Content.ReadAsStringAsync(), id);
        Assert.Equal(Findings, incident.GetProperty("findings").GetString());
        Assert.Equal(ApiData.IncidentTeam, incident.GetProperty("assignedTeam").GetString());
    }

    [Fact]
    public async Task A_caller_without_a_community_claim_sees_no_incidents()
    {
        await CreateIncidentWithFindingsAsync(fixture.StaffClient(1));

        var response = await fixture.AnonymousClient().GetAsync("/api/uptime/incidents?page=1&pageSize=50");

        await ApiData.AssertStatusAsync(HttpStatusCode.OK, response);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(JsonValueKind.Array, json.RootElement.ValueKind);
        Assert.Equal(0, json.RootElement.GetArrayLength());
    }

    [Fact]
    public async Task A_token_without_a_community_claim_sees_no_incidents()
    {
        await CreateIncidentWithFindingsAsync(fixture.StaffClient(1));
        var client = PostgresFixture.ClientWith(fixture.Factory, fixture.Tokens.Create(null));

        var response = await client.GetAsync("/api/uptime/incidents?page=1&pageSize=50");

        await ApiData.AssertStatusAsync(HttpStatusCode.OK, response);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(JsonValueKind.Array, json.RootElement.ValueKind);
        Assert.Equal(0, json.RootElement.GetArrayLength());
    }

    private const string Findings = "Integration findings: the cache node ran out of memory.";

    private static async Task<int> CreateIncidentWithFindingsAsync(HttpClient staff)
    {
        var id = await ApiData.CreateIncidentAsync(
            staff, new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Utc), ApiData.UniqueName("Findings"));
        var response = await staff.PatchAsJsonAsync($"/api/incidents/{id}/findings", new { findings = Findings });
        await ApiData.AssertStatusAsync(HttpStatusCode.OK, response);
        return id;
    }

    private static JsonElement FindIncident(string body, int id)
    {
        using var json = JsonDocument.Parse(body);
        Assert.Equal(JsonValueKind.Array, json.RootElement.ValueKind);
        foreach (var item in json.RootElement.EnumerateArray())
        {
            if (item.GetProperty("id").GetInt32() == id)
                return item.Clone();
        }

        Assert.Fail($"The incident {id} is not in the list: {body}");
        return default;
    }
}
