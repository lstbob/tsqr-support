using System.Text.Json;
using Reqnroll;
using TSQR.Support.E2E.Support;

namespace TSQR.Support.E2E.Steps;

[Binding]
public sealed class CommentSteps(ScenarioState state)
{
    private readonly ApiSteps api = new(state);

    [Given("I have posted the comment {string} to the submitted ticket")]
    [When("I post the comment {string} to the submitted ticket")]
    public async Task PostComment(string body)
    {
        await api.WhenIPost($"/api/tickets/{RequireTicketId()}/comments", CommentBody(body));
    }

    [When("I post a comment of {int} characters to the submitted ticket")]
    public Task PostLongComment(int length) =>
        api.WhenIPost($"/api/tickets/{RequireTicketId()}/comments", CommentBody(new string('x', length)));

    [Given("I have posted {int} comments to the submitted ticket")]
    public async Task PostComments(int count)
    {
        for (var i = 1; i <= count; i++)
        {
            await api.WhenIPost($"/api/tickets/{RequireTicketId()}/comments", CommentBody($"E2E: comment {i}"));
            Assert.Equal(200, (int)state.Response!.StatusCode);
        }
    }

    [When("I post the comment {string} to ticket {int}")]
    public Task PostCommentToTicket(string body, int ticketId) =>
        api.WhenIPost($"/api/tickets/{ticketId}/comments", CommentBody(body));

    [When("I send a GET request to the comments of the submitted ticket")]
    public Task ListComments() => api.WhenIGet($"/api/tickets/{RequireTicketId()}/comments");

    [When("I send a GET request to the comments of the submitted ticket with page {int} and page size {int}")]
    public Task ListCommentsPaged(int page, int pageSize) =>
        api.WhenIGet($"/api/tickets/{RequireTicketId()}/comments?page={page}&pageSize={pageSize}");

    private static string CommentBody(string body) => JsonSerializer.Serialize(new { body });

    private int RequireTicketId() =>
        state.TicketId ?? throw new InvalidOperationException("No ticket was submitted.");
}
