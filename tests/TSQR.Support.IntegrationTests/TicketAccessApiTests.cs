using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TSQR.Common.Authorization;
using TSQR.Support.Application.Queries;

namespace TSQR.Support.IntegrationTests;

[Collection(IntegrationCollection.Name)]
public sealed class TicketAccessApiTests(PostgresFixture fixture)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task A_caller_who_is_not_signed_in_cannot_list_tickets()
    {
        var response = await fixture.AnonymousClient().GetAsync("/api/tickets?page=1&pageSize=10");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task A_caller_who_is_not_signed_in_cannot_read_a_ticket()
    {
        var communityId = PostgresFixture.NextCommunityId();
        var id = await ApiData.SubmitTicketAsync(fixture.MemberClient(communityId), ApiData.UniqueName("Anonymous read"));

        var response = await fixture.AnonymousClient().GetAsync($"/api/tickets/{id}");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task A_member_sees_only_their_own_tickets()
    {
        var communityId = PostgresFixture.NextCommunityId();
        var alice = MemberClient(communityId, "alice@example.org");
        var bob = MemberClient(communityId, "bob@example.org");
        var alicesPrinter = ApiData.UniqueName("Alice's printer");
        var bobsLogin = ApiData.UniqueName("Bob's login");
        var aliceTicket = await ApiData.SubmitTicketAsync(alice, alicesPrinter);
        var bobTicket = await ApiData.SubmitTicketAsync(bob, bobsLogin);

        var alicesList = await ApiData.GetAsync<List<TicketListItemDto>>(alice, "/api/tickets?page=1&pageSize=50");

        Assert.Contains(alicesList, t => t.Subject == alicesPrinter && t.Id == aliceTicket);
        Assert.DoesNotContain(alicesList, t => t.Subject == bobsLogin || t.Id == bobTicket);

        var bobsList = await ApiData.GetAsync<List<TicketListItemDto>>(bob, "/api/tickets?page=1&pageSize=50");
        Assert.Contains(bobsList, t => t.Id == bobTicket);
        Assert.DoesNotContain(bobsList, t => t.Id == aliceTicket);
    }

    [Fact]
    public async Task A_member_sees_only_their_own_tickets_with_the_status_and_recent_filters()
    {
        var communityId = PostgresFixture.NextCommunityId();
        var alice = MemberClient(communityId, "alice@example.org");
        var bob = MemberClient(communityId, "bob@example.org");
        var aliceTicket = await ApiData.SubmitTicketAsync(alice, ApiData.UniqueName("Alice's printer"));
        var bobTicket = await ApiData.SubmitTicketAsync(bob, ApiData.UniqueName("Bob's login"));

        var open = await ApiData.GetAsync<List<TicketListItemDto>>(alice, "/api/tickets?status=1&page=1&pageSize=50");
        var recent = await ApiData.GetAsync<List<TicketListItemDto>>(alice, "/api/tickets?recent=true&page=1&pageSize=50");

        Assert.Equal([aliceTicket], open.Select(t => t.Id));
        Assert.Equal([aliceTicket], recent.Select(t => t.Id));
        Assert.DoesNotContain(open, t => t.Id == bobTicket);
    }

    [Fact]
    public async Task A_member_reads_their_own_ticket()
    {
        var communityId = PostgresFixture.NextCommunityId();
        var alice = MemberClient(communityId, "alice@example.org");
        var id = await ApiData.SubmitTicketAsync(alice, ApiData.UniqueName("Alice's printer"));

        var ticket = await ApiData.GetAsync<TicketDetailDto>(alice, $"/api/tickets/{id}");

        Assert.Equal(id, ticket.Id);
    }

    [Fact]
    public async Task A_member_cannot_read_another_members_ticket()
    {
        var communityId = PostgresFixture.NextCommunityId();
        var alice = MemberClient(communityId, "alice@example.org");
        var bob = MemberClient(communityId, "bob@example.org");
        var bobTicket = await ApiData.SubmitTicketAsync(bob, ApiData.UniqueName("Bob's login"));

        var response = await alice.GetAsync($"/api/tickets/{bobTicket}");

        await ApiData.AssertStatusAsync(HttpStatusCode.NotFound, response);
        var error = await response.Content.ReadFromJsonAsync<JsonElement>(Json);
        Assert.Equal("TicketNotFound", error.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Support_staff_see_every_ticket_of_their_community()
    {
        var communityId = PostgresFixture.NextCommunityId();
        var alice = MemberClient(communityId, "alice@example.org");
        var bob = MemberClient(communityId, "bob@example.org");
        var alicesPrinter = ApiData.UniqueName("Alice's printer");
        var bobsLogin = ApiData.UniqueName("Bob's login");
        var aliceTicket = await ApiData.SubmitTicketAsync(alice, alicesPrinter);
        var bobTicket = await ApiData.SubmitTicketAsync(bob, bobsLogin);
        var staff = fixture.StaffClient(communityId);

        var tickets = await ApiData.GetAsync<List<TicketListItemDto>>(staff, "/api/tickets?page=1&pageSize=50");

        Assert.Contains(tickets, t => t.Subject == alicesPrinter && t.Id == aliceTicket);
        Assert.Contains(tickets, t => t.Subject == bobsLogin && t.Id == bobTicket);

        var bobsDetail = await ApiData.GetAsync<TicketDetailDto>(staff, $"/api/tickets/{bobTicket}");
        Assert.Equal(bobTicket, bobsDetail.Id);
    }

    [Fact]
    public async Task Support_staff_do_not_see_tickets_of_another_community()
    {
        var communityId = PostgresFixture.NextCommunityId();
        var ticket = await ApiData.SubmitTicketAsync(MemberClient(communityId, "alice@example.org"), ApiData.UniqueName("Alice's printer"));
        var otherStaff = fixture.StaffClient(PostgresFixture.NextCommunityId());

        var tickets = await ApiData.GetAsync<List<TicketListItemDto>>(otherStaff, "/api/tickets?page=1&pageSize=50");
        var detail = await otherStaff.GetAsync($"/api/tickets/{ticket}");

        Assert.DoesNotContain(tickets, t => t.Id == ticket);
        Assert.Equal(HttpStatusCode.NotFound, detail.StatusCode);
    }

    [Fact]
    public async Task A_token_without_a_community_claim_cannot_list_tickets()
    {
        var client = PostgresFixture.ClientWith(fixture.Factory, fixture.Tokens.Create(null));

        var response = await client.GetAsync("/api/tickets?page=1&pageSize=10");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task A_token_without_a_community_claim_cannot_list_tickets_even_with_support_manage()
    {
        await ApiData.SubmitTicketAsync(fixture.MemberClient(1), ApiData.UniqueName("Community 1 ticket"));
        var client = PostgresFixture.ClientWith(
            fixture.Factory, fixture.Tokens.Create(null, Permissions.SupportManage));

        var response = await client.GetAsync("/api/tickets?page=1&pageSize=10");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task A_token_without_a_community_claim_cannot_read_a_ticket_of_community_1()
    {
        var subject = Guid.NewGuid();
        var member = PostgresFixture.ClientWith(
            fixture.Factory, fixture.Tokens.CreateFor(subject, "member@example.org", 1));
        var id = await ApiData.SubmitTicketAsync(member, ApiData.UniqueName("Community 1 ticket"));
        var client = PostgresFixture.ClientWith(
            fixture.Factory, fixture.Tokens.CreateFor(subject, "member@example.org", null));

        var response = await client.GetAsync($"/api/tickets/{id}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private HttpClient MemberClient(int communityId, string email) =>
        PostgresFixture.ClientWith(fixture.Factory, fixture.Tokens.CreateFor(Guid.NewGuid(), email, communityId));
}
