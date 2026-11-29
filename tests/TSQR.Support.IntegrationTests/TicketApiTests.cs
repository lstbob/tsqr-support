using System.Net;
using System.Net.Http.Json;
using TSQR.Support.Application.Queries;

namespace TSQR.Support.IntegrationTests;

[Collection(IntegrationCollection.Name)]
public sealed class TicketApiTests(PostgresFixture fixture)
{
    [Fact]
    public async Task A_member_submits_a_ticket()
    {
        var communityId = PostgresFixture.NextCommunityId();
        var subject = Guid.NewGuid();
        const string email = "member@example.org";
        var member = PostgresFixture.ClientWith(
            fixture.Factory, fixture.Tokens.CreateFor(subject, email, communityId));
        var title = ApiData.UniqueName("Integration ticket");

        var id = await ApiData.SubmitTicketAsync(member, title);

        var ticket = await ApiData.GetAsync<TicketDetailDto>(member, $"/api/tickets/{id}");
        Assert.Equal(id, ticket.Id);
        Assert.Equal(title, ticket.Subject);
        Assert.Equal("BugReport", ticket.Category);
        Assert.Equal(ApiData.TicketDescription, ticket.Description);
        Assert.Equal(ApiData.HighPriority, ticket.Priority);
        Assert.Equal("Open", ticket.Status);
        Assert.Equal(email, ticket.SubmitterEmail);
        Assert.Equal(subject, ticket.SubmitterMemberId);
        Assert.Null(ticket.AssignedTo);
        Assert.Null(ticket.ResolvedAt);
        var age = DateTime.UtcNow - ApiData.AsUtc(ticket.ReportedAt);
        Assert.InRange(age, TimeSpan.FromMinutes(-5), TimeSpan.FromMinutes(5));

        var otherCommunity = fixture.MemberClient(PostgresFixture.NextCommunityId());
        var fromOtherCommunity = await otherCommunity.GetAsync($"/api/tickets/{id}");
        Assert.Equal(HttpStatusCode.NotFound, fromOtherCommunity.StatusCode);
    }

    [Fact]
    public async Task The_ticket_list_is_paginated_and_scoped_to_the_community()
    {
        var communityId = PostgresFixture.NextCommunityId();
        var member = fixture.MemberClient(communityId);
        var first = await ApiData.SubmitTicketAsync(member, ApiData.UniqueName("First"));
        var second = await ApiData.SubmitTicketAsync(member, ApiData.UniqueName("Second"));
        var third = await ApiData.SubmitTicketAsync(member, ApiData.UniqueName("Third"));

        var page1 = await ApiData.GetAsync<List<TicketListItemDto>>(member, "/api/tickets?page=1&pageSize=2");
        var page2 = await ApiData.GetAsync<List<TicketListItemDto>>(member, "/api/tickets?page=2&pageSize=2");

        Assert.Equal([third, second], page1.Select(t => t.Id));
        Assert.Equal([first], page2.Select(t => t.Id));

        var otherCommunity = fixture.MemberClient(PostgresFixture.NextCommunityId());
        var others = await ApiData.GetAsync<List<TicketListItemDto>>(otherCommunity, "/api/tickets?page=1&pageSize=50");
        Assert.Empty(others);
    }

    [Fact]
    public async Task Support_staff_move_a_ticket_to_in_progress()
    {
        var communityId = PostgresFixture.NextCommunityId();
        var id = await ApiData.SubmitTicketAsync(fixture.MemberClient(communityId), ApiData.UniqueName("Open ticket"));
        var staff = fixture.StaffClient(communityId);

        var response = await staff.PatchAsJsonAsync($"/api/tickets/{id}", new { status = 2, assignedTo = "Agent One" });

        await ApiData.AssertStatusAsync(HttpStatusCode.OK, response);
        var ticket = await ApiData.GetAsync<TicketDetailDto>(staff, $"/api/tickets/{id}");
        Assert.Equal("InProgress", ticket.Status);
        Assert.Equal("Agent One", ticket.AssignedTo);
    }
}
