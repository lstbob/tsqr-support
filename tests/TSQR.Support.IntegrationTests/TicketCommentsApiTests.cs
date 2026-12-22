using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Dapper;
using Npgsql;

namespace TSQR.Support.IntegrationTests;

[Collection(IntegrationCollection.Name)]
public sealed class TicketCommentsApiTests(PostgresFixture fixture)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task The_submitter_posts_and_reads_back_a_comment()
    {
        var alice = Member(PostgresFixture.NextCommunityId(), out _);
        var ticket = await ApiData.SubmitTicketAsync(alice, ApiData.UniqueName("Printer"));

        var response = await Post(alice, ticket, "  Any news on this?  ");

        await ApiData.AssertStatusAsync(HttpStatusCode.OK, response);
        var created = await response.Content.ReadFromJsonAsync<JsonElement>(Json);
        Assert.True(created.GetProperty("id").GetInt32() > 0);
        var comments = await ApiData.GetAsync<List<JsonElement>>(alice, $"/api/tickets/{ticket}/comments");
        var comment = Assert.Single(comments);
        Assert.Equal("Any news on this?", comment.GetProperty("body").GetString());
        Assert.Equal(created.GetProperty("id").GetInt32(), comment.GetProperty("id").GetInt32());
    }

    [Fact]
    public async Task Support_staff_comment_on_a_members_ticket_and_the_member_reads_it()
    {
        var communityId = PostgresFixture.NextCommunityId();
        var alice = Member(communityId, out _);
        var staff = fixture.StaffClient(communityId);
        var ticket = await ApiData.SubmitTicketAsync(alice, ApiData.UniqueName("Printer"));

        await ApiData.AssertStatusAsync(HttpStatusCode.OK, await Post(staff, ticket, "We are looking into it"));

        var asStaff = await ApiData.GetAsync<List<JsonElement>>(staff, $"/api/tickets/{ticket}/comments");
        var asAlice = await ApiData.GetAsync<List<JsonElement>>(alice, $"/api/tickets/{ticket}/comments");
        Assert.Single(asStaff);
        Assert.Equal("We are looking into it", Assert.Single(asAlice).GetProperty("body").GetString());
    }

    [Fact]
    public async Task Another_member_gets_404_when_posting_or_listing()
    {
        var communityId = PostgresFixture.NextCommunityId();
        var alice = Member(communityId, out _);
        var bob = Member(communityId, out _);
        var ticket = await ApiData.SubmitTicketAsync(alice, ApiData.UniqueName("Printer"));
        await ApiData.AssertStatusAsync(HttpStatusCode.OK, await Post(alice, ticket, "Mine"));

        var post = await Post(bob, ticket, "Me too");
        var list = await bob.GetAsync($"/api/tickets/{ticket}/comments");

        await AssertNotFound(post);
        await AssertNotFound(list);
        var comments = await ApiData.GetAsync<List<JsonElement>>(alice, $"/api/tickets/{ticket}/comments");
        Assert.Single(comments);
    }

    [Fact]
    public async Task A_caller_who_is_not_signed_in_gets_401()
    {
        var alice = Member(PostgresFixture.NextCommunityId(), out _);
        var ticket = await ApiData.SubmitTicketAsync(alice, ApiData.UniqueName("Printer"));
        var anonymous = fixture.AnonymousClient();

        var post = await Post(anonymous, ticket, "Hello");
        var list = await anonymous.GetAsync($"/api/tickets/{ticket}/comments");

        Assert.Equal(HttpStatusCode.Unauthorized, post.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, list.StatusCode);
    }

    [Fact]
    public async Task A_token_without_a_community_claim_gets_403()
    {
        var subject = Guid.NewGuid();
        var member = PostgresFixture.ClientWith(fixture.Factory, fixture.Tokens.CreateFor(subject, "member@example.org", 1));
        var ticket = await ApiData.SubmitTicketAsync(member, ApiData.UniqueName("Printer"));
        var noCommunity = PostgresFixture.ClientWith(fixture.Factory, fixture.Tokens.CreateFor(subject, "member@example.org", null));

        var post = await Post(noCommunity, ticket, "Hello");
        var list = await noCommunity.GetAsync($"/api/tickets/{ticket}/comments");

        Assert.Equal(HttpStatusCode.Forbidden, post.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, list.StatusCode);
    }

    [Fact]
    public async Task A_staff_member_of_another_community_gets_404()
    {
        var alice = Member(PostgresFixture.NextCommunityId(), out _);
        var ticket = await ApiData.SubmitTicketAsync(alice, ApiData.UniqueName("Printer"));
        var other = fixture.StaffClient(PostgresFixture.NextCommunityId());

        await AssertNotFound(await other.GetAsync($"/api/tickets/{ticket}/comments"));
        await AssertNotFound(await Post(other, ticket, "Hello"));
    }

    [Fact]
    public async Task A_comment_cannot_be_posted_to_a_ticket_that_does_not_exist()
    {
        var staff = fixture.StaffClient(PostgresFixture.NextCommunityId());

        await AssertNotFound(await Post(staff, 999999999, "Hello"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task A_blank_comment_gives_400(string body)
    {
        var alice = Member(PostgresFixture.NextCommunityId(), out _);
        var ticket = await ApiData.SubmitTicketAsync(alice, ApiData.UniqueName("Printer"));

        var response = await Post(alice, ticket, body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(await ApiData.GetAsync<List<JsonElement>>(alice, $"/api/tickets/{ticket}/comments"));
    }

    [Fact]
    public async Task A_2001_character_comment_gives_400_and_2000_is_accepted()
    {
        var alice = Member(PostgresFixture.NextCommunityId(), out _);
        var ticket = await ApiData.SubmitTicketAsync(alice, ApiData.UniqueName("Printer"));

        var tooLong = await Post(alice, ticket, new string('a', 2001));
        var exact = await Post(alice, ticket, new string('b', 2000));

        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
        await ApiData.AssertStatusAsync(HttpStatusCode.OK, exact);
        Assert.Single(await ApiData.GetAsync<List<JsonElement>>(alice, $"/api/tickets/{ticket}/comments"));
    }

    [Fact]
    public async Task A_closed_ticket_rejects_comments()
    {
        var communityId = PostgresFixture.NextCommunityId();
        var alice = Member(communityId, out _);
        var staff = fixture.StaffClient(communityId);
        var ticket = await ApiData.SubmitTicketAsync(alice, ApiData.UniqueName("Printer"));
        foreach (var status in new[] { 2, 3, 4 })
        {
            var patch = await staff.PatchAsJsonAsync($"/api/tickets/{ticket}", new { status, assignedTo = "Support" });
            await ApiData.AssertStatusAsync(HttpStatusCode.OK, patch);
        }

        var response = await Post(alice, ticket, "One more thing");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(await ApiData.GetAsync<List<JsonElement>>(alice, $"/api/tickets/{ticket}/comments"));
    }

    [Fact]
    public async Task Comments_are_listed_oldest_first_one_page_at_a_time()
    {
        var alice = Member(PostgresFixture.NextCommunityId(), out _);
        var ticket = await ApiData.SubmitTicketAsync(alice, ApiData.UniqueName("Printer"));
        for (var i = 1; i <= 5; i++)
            await ApiData.AssertStatusAsync(HttpStatusCode.OK, await Post(alice, ticket, $"Comment {i}"));

        var page1 = await Bodies(alice, ticket, 1, 2);
        var page2 = await Bodies(alice, ticket, 2, 2);
        var page3 = await Bodies(alice, ticket, 3, 2);
        var page4 = await Bodies(alice, ticket, 4, 2);

        Assert.Equal(["Comment 1", "Comment 2"], page1);
        Assert.Equal(["Comment 3", "Comment 4"], page2);
        Assert.Equal(["Comment 5"], page3);
        Assert.Empty(page4);
    }

    [Fact]
    public async Task Commenting_leaves_the_ticket_status_and_assignee_alone()
    {
        var communityId = PostgresFixture.NextCommunityId();
        var alice = Member(communityId, out _);
        var staff = fixture.StaffClient(communityId);
        var ticket = await ApiData.SubmitTicketAsync(alice, ApiData.UniqueName("Printer"));
        var patch = await staff.PatchAsJsonAsync($"/api/tickets/{ticket}", new { status = 2, assignedTo = "Backend Team" });
        await ApiData.AssertStatusAsync(HttpStatusCode.OK, patch);

        await ApiData.AssertStatusAsync(HttpStatusCode.OK, await Post(alice, ticket, "Any news on this?"));

        var detail = await ApiData.GetAsync<JsonElement>(alice, $"/api/tickets/{ticket}");
        Assert.Equal("InProgress", detail.GetProperty("status").GetString());
        Assert.Equal("Backend Team", detail.GetProperty("assignedTo").GetString());
        Assert.Equal(JsonValueKind.Null, detail.GetProperty("resolvedAt").ValueKind);
    }

    [Fact]
    public async Task Comments_survive_the_init_scripts_running_again()
    {
        var alice = Member(PostgresFixture.NextCommunityId(), out _);
        var ticket = await ApiData.SubmitTicketAsync(alice, ApiData.UniqueName("Printer"));
        await ApiData.AssertStatusAsync(HttpStatusCode.OK, await Post(alice, ticket, "Before"));

        await fixture.ReapplyScriptsAsync();

        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        var stored = await connection.ExecuteScalarAsync<long>(
            "SELECT COUNT(*) FROM TicketComments WHERE TicketId = @ticket", new { ticket });
        Assert.Equal(1, stored);
        await ApiData.AssertStatusAsync(HttpStatusCode.OK, await Post(alice, ticket, "After"));
    }

    private HttpClient Member(int communityId, out Guid subject)
    {
        subject = Guid.NewGuid();
        return PostgresFixture.ClientWith(
            fixture.Factory, fixture.Tokens.CreateFor(subject, "member@example.org", communityId));
    }

    private static Task<HttpResponseMessage> Post(HttpClient client, int ticket, string body) =>
        client.PostAsJsonAsync($"/api/tickets/{ticket}/comments", new { body });

    private static async Task AssertNotFound(HttpResponseMessage response)
    {
        await ApiData.AssertStatusAsync(HttpStatusCode.NotFound, response);
        var error = await response.Content.ReadFromJsonAsync<JsonElement>(Json);
        Assert.Equal("TicketNotFound", error.GetProperty("code").GetString());
    }

    private static async Task<List<string?>> Bodies(HttpClient client, int ticket, int page, int pageSize)
    {
        var comments = await ApiData.GetAsync<List<JsonElement>>(
            client, $"/api/tickets/{ticket}/comments?page={page}&pageSize={pageSize}");
        return comments.Select(c => c.GetProperty("body").GetString()).ToList();
    }
}
