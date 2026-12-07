using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using TSQR.Common.Authorization;
using TSQR.Support.Application.Queries;

namespace TSQR.Support.IntegrationTests;

[Collection(IntegrationCollection.Name)]
public sealed class AuthorizationApiTests(PostgresFixture fixture)
{
    [Fact]
    public async Task Support_staff_without_a_community_claim_cannot_create_an_incident()
    {
        var client = PostgresFixture.ClientWith(fixture.Factory, fixture.Tokens.Create(null, Permissions.SupportManage));
        var serviceName = ApiData.UniqueName("No community");

        var response = await client.PostAsJsonAsync(
            "/api/incidents",
            ApiData.IncidentBody(new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc), serviceName));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var defaultCommunity = await ApiData.GetAsync<List<IncidentDto>>(
            fixture.StaffClient(1), "/api/uptime/incidents?page=1&pageSize=100");
        Assert.DoesNotContain(defaultCommunity, i => i.ServiceName == serviceName);
    }

    [Fact]
    public async Task A_user_without_a_community_claim_cannot_submit_a_ticket()
    {
        var client = PostgresFixture.ClientWith(fixture.Factory, fixture.Tokens.Create(null));
        var subject = ApiData.UniqueName("No community");

        var response = await client.PostAsJsonAsync("/api/tickets", ApiData.TicketBody(subject));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var defaultCommunity = await ApiData.GetAsync<List<TicketListItemDto>>(
            fixture.StaffClient(1), "/api/tickets?page=1&pageSize=200");
        Assert.DoesNotContain(defaultCommunity, t => t.Subject == subject);
    }

    [Theory]
    [InlineData("POST", "/api/tickets")]
    [InlineData("PATCH", "/api/tickets/{id}")]
    [InlineData("POST", "/api/incidents")]
    [InlineData("PATCH", "/api/incidents/{id}/escalate")]
    [InlineData("PATCH", "/api/incidents/{id}/findings")]
    [InlineData("PATCH", "/api/incidents/{id}/resolve")]
    public async Task Every_protected_endpoint_without_a_community_claim_returns_403(string method, string route)
    {
        var communityId = PostgresFixture.NextCommunityId();
        var ticketId = await ApiData.SubmitTicketAsync(fixture.MemberClient(communityId), ApiData.UniqueName("Target"));
        var incidentId = await ApiData.CreateIncidentAsync(
            fixture.StaffClient(communityId), new DateTime(2026, 4, 2, 0, 0, 0, DateTimeKind.Utc), ApiData.UniqueName("Target"));
        var path = route.Contains("tickets", StringComparison.Ordinal)
            ? route.Replace("{id}", ticketId.ToString())
            : route.Replace("{id}", incidentId.ToString());
        object body = route switch
        {
            "/api/tickets" => ApiData.TicketBody(ApiData.UniqueName("No community")),
            "/api/tickets/{id}" => new { status = 2, assignedTo = "Agent One" },
            "/api/incidents" => ApiData.IncidentBody(new DateTime(2026, 4, 3, 0, 0, 0, DateTimeKind.Utc), ApiData.UniqueName("No community")),
            "/api/incidents/{id}/findings" => new { findings = "Root cause." },
            "/api/incidents/{id}/resolve" => new { resolvedAt = DateTime.UtcNow },
            _ => new { },
        };
        var client = PostgresFixture.ClientWith(fixture.Factory, fixture.Tokens.Create(null, Permissions.SupportManage));

        var response = await client.SendAsync(new HttpRequestMessage(new HttpMethod(method), path)
        {
            Content = JsonContent.Create(body),
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task A_contact_message_without_a_community_claim_is_refused()
    {
        var name = ApiData.UniqueName("No community");

        var response = await fixture.AnonymousClient().PostAsJsonAsync(
            "/api/contact",
            new { name, email = "visitor@example.org", message = "Please call me back." });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var defaultCommunity = await ApiData.GetAsync<List<TicketListItemDto>>(
            fixture.StaffClient(1), "/api/tickets?page=1&pageSize=200");
        Assert.DoesNotContain(defaultCommunity, t => t.Subject == $"Contact from {name}");
    }

    [Fact]
    public async Task A_contact_message_with_a_token_without_a_community_claim_is_refused()
    {
        var name = ApiData.UniqueName("No community");
        var client = PostgresFixture.ClientWith(fixture.Factory, fixture.Tokens.Create(null));

        var response = await client.PostAsJsonAsync(
            "/api/contact",
            new { name, email = "visitor@example.org", message = "Please call me back." });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var defaultCommunity = await ApiData.GetAsync<List<TicketListItemDto>>(
            fixture.StaffClient(1), "/api/tickets?page=1&pageSize=200");
        Assert.DoesNotContain(defaultCommunity, t => t.Subject == $"Contact from {name}");
    }

    [Fact]
    public async Task A_contact_message_with_a_community_claim_is_stored_in_that_community()
    {
        var communityId = PostgresFixture.NextCommunityId();
        var name = ApiData.UniqueName("Visitor");

        var response = await fixture.MemberClient(communityId).PostAsJsonAsync(
            "/api/contact",
            new { name, email = "visitor@example.org", message = "Please call me back." });

        await ApiData.AssertStatusAsync(HttpStatusCode.OK, response);
        var tickets = await ApiData.GetAsync<List<TicketListItemDto>>(
            fixture.StaffClient(communityId), "/api/tickets?page=1&pageSize=50");
        Assert.Contains(tickets, t => t.Subject == $"Contact from {name}");
    }

    [Fact]
    public async Task An_anonymous_contact_message_is_stored_in_the_selected_community()
    {
        var communityId = PostgresFixture.NextCommunityId();
        var name = ApiData.UniqueName("Anonymous visitor");

        var response = await fixture.AnonymousClient().PostAsJsonAsync(
            "/api/contact",
            new { name, email = "visitor@example.org", message = "Please call me back.", communityId });

        await ApiData.AssertStatusAsync(HttpStatusCode.OK, response);
        var tickets = await ApiData.GetAsync<List<TicketListItemDto>>(
            fixture.StaffClient(communityId), "/api/tickets?page=1&pageSize=50");
        Assert.Contains(tickets, t => t.Subject == $"Contact from {name}");
    }

    [Fact]
    public async Task An_anonymous_contact_message_with_a_community_id_below_one_is_refused()
    {
        var name = ApiData.UniqueName("Bad community");

        var response = await fixture.AnonymousClient().PostAsJsonAsync(
            "/api/contact",
            new { name, email = "visitor@example.org", message = "Please call me back.", communityId = 0 });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var defaultCommunity = await ApiData.GetAsync<List<TicketListItemDto>>(
            fixture.StaffClient(1), "/api/tickets?page=1&pageSize=200");
        Assert.DoesNotContain(defaultCommunity, t => t.Subject == $"Contact from {name}");
    }

    [Fact]
    public async Task A_contact_message_with_a_community_claim_ignores_the_community_of_the_body()
    {
        var claimCommunity = PostgresFixture.NextCommunityId();
        var bodyCommunity = PostgresFixture.NextCommunityId();
        var name = ApiData.UniqueName("Member");

        var response = await fixture.MemberClient(claimCommunity).PostAsJsonAsync(
            "/api/contact",
            new { name, email = "visitor@example.org", message = "Please call me back.", communityId = bodyCommunity });

        await ApiData.AssertStatusAsync(HttpStatusCode.OK, response);
        var claimTickets = await ApiData.GetAsync<List<TicketListItemDto>>(
            fixture.StaffClient(claimCommunity), "/api/tickets?page=1&pageSize=50");
        var bodyTickets = await ApiData.GetAsync<List<TicketListItemDto>>(
            fixture.StaffClient(bodyCommunity), "/api/tickets?page=1&pageSize=50");
        Assert.Contains(claimTickets, t => t.Subject == $"Contact from {name}");
        Assert.DoesNotContain(bodyTickets, t => t.Subject == $"Contact from {name}");
    }

    [Fact]
    public async Task A_member_without_the_support_manage_permission_cannot_create_an_incident()
    {
        var communityId = PostgresFixture.NextCommunityId();
        var member = fixture.MemberClient(communityId);

        var response = await member.PostAsJsonAsync(
            "/api/incidents",
            ApiData.IncidentBody(new DateTime(2026, 4, 4, 0, 0, 0, DateTimeKind.Utc), ApiData.UniqueName("Member")));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var incidents = await ApiData.GetAsync<List<IncidentDto>>(member, "/api/uptime/incidents?page=1&pageSize=50");
        Assert.Empty(incidents);
    }

    [Fact]
    public async Task A_caller_without_a_token_cannot_submit_a_ticket()
    {
        var response = await fixture.AnonymousClient().PostAsJsonAsync(
            "/api/tickets", ApiData.TicketBody(ApiData.UniqueName("Anonymous")));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task A_caller_with_a_token_signed_by_an_unknown_key_cannot_submit_a_ticket()
    {
        using var otherKey = RSA.Create(2048);
        var client = PostgresFixture.ClientWith(
            fixture.Factory, fixture.Tokens.CreateWithKey(otherKey, PostgresFixture.NextCommunityId()));

        var response = await client.PostAsJsonAsync("/api/tickets", ApiData.TicketBody(ApiData.UniqueName("Unknown key")));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
