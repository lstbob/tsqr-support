using System.Text.Json;
using Reqnroll;
using TSQR.Support.E2E.Support;

namespace TSQR.Support.E2E.Steps;

[Binding]
public sealed class TicketSteps(ScenarioState state)
{
    private readonly ApiSteps api = new(state);

    [Given("I have submitted a ticket with subject {string}")]
    public async Task GivenIHaveSubmittedATicketWithSubject(string subject)
    {
        await api.GivenIAmSignedInAsTheAdmin();
        await SubmitTicket(subject);
    }

    [Given("I have submitted {int} tickets")]
    public async Task GivenIHaveSubmittedTickets(int count)
    {
        await api.GivenIAmSignedInAsTheAdmin();
        for (var i = 1; i <= count; i++)
        {
            await SubmitTicket($"E2E: paging ticket {i}");
        }
    }

    [When("I send a GET request to the submitted ticket")]
    public Task WhenIGetTheSubmittedTicket() => api.WhenIGet($"/api/tickets/{RequireTicketId()}");

    [Given("I change the submitted ticket to status {int}")]
    [When("I change the submitted ticket to status {int}")]
    public Task WhenIChangeTheSubmittedTicketToStatus(int status)
    {
        var body = JsonSerializer.Serialize(new { status, assignedTo = "E2E Support Team" });
        return api.WhenIPatch($"/api/tickets/{RequireTicketId()}", body);
    }

    [When("I remember the ticket ids in the response")]
    public void WhenIRememberTheTicketIds()
    {
        foreach (var id in ResponseIds())
        {
            state.RememberedTicketIds.Add(id);
        }
    }

    [Then("the response JSON {string} is the id of the submitted ticket")]
    public void ThenTheResponseJsonIsTheIdOfTheSubmittedTicket(string jsonPath)
    {
        using var json = JsonDocument.Parse(state.Body!);
        Assert.True(json.RootElement.TryGetProperty(jsonPath, out var element), $"The response JSON has no value at \"{jsonPath}\".");
        Assert.Equal(RequireTicketId(), element.GetInt32());
    }

    [Then("the response JSON array has {int} items")]
    public void ThenTheResponseJsonArrayHasItems(int count)
    {
        using var json = JsonDocument.Parse(state.Body!);
        Assert.Equal(JsonValueKind.Array, json.RootElement.ValueKind);
        Assert.Equal(count, json.RootElement.GetArrayLength());
    }

    [Then("the response JSON array contains the submitted ticket")]
    public void ThenTheResponseJsonArrayContainsTheSubmittedTicket()
    {
        var ticketId = RequireTicketId();
        Assert.True(ResponseIds().Contains(ticketId), $"The ticket {ticketId} is not in the response.");
    }

    [Then("none of the remembered ticket ids is in the response")]
    public void ThenNoneOfTheRememberedTicketIdsIsInTheResponse()
    {
        Assert.NotEmpty(state.RememberedTicketIds);
        var ids = ResponseIds();
        var repeated = state.RememberedTicketIds.Where(ids.Contains).ToList();
        Assert.True(repeated.Count == 0, $"The response repeats the ticket ids: {string.Join(", ", repeated)}.");
    }

    private async Task SubmitTicket(string subject)
    {
        var body = JsonSerializer.Serialize(new
        {
            subject,
            category = 1,
            description = "A ticket from the e2e suite.",
            priority = 2,
        });
        await api.WhenIPost("/api/tickets", body);
        Assert.Equal(200, (int)state.Response!.StatusCode);

        using var json = JsonDocument.Parse(state.Body!);
        state.TicketId = json.RootElement.GetProperty("id").GetInt32();
    }

    private int RequireTicketId() =>
        state.TicketId ?? throw new InvalidOperationException("No ticket was submitted.");

    private List<int> ResponseIds()
    {
        using var json = JsonDocument.Parse(state.Body!);
        Assert.Equal(JsonValueKind.Array, json.RootElement.ValueKind);
        return json.RootElement.EnumerateArray().Select(item => item.GetProperty("id").GetInt32()).ToList();
    }
}
