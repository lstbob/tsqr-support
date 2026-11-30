using System.Text.Json;
using Reqnroll;
using TSQR.Support.E2E.Support;

namespace TSQR.Support.E2E.Steps;

[Binding]
public sealed class IncidentSteps(ScenarioState state)
{
    private readonly ApiSteps api = new(state);

    [Given("I have reported an incident for the service {string}")]
    public async Task GivenIHaveReportedAnIncident(string serviceName)
    {
        await api.GivenIAmSignedInAsTheAdmin();
        var body = JsonSerializer.Serialize(new
        {
            serviceName,
            durationMinutes = 15,
            description = "An incident from the e2e suite.",
            assignedTeam = "E2E Support Team",
        });
        await api.WhenIPost("/api/incidents", body);
        Assert.Equal(200, (int)state.Response!.StatusCode);

        using var json = JsonDocument.Parse(state.Body!);
        state.IncidentId = json.RootElement.GetProperty("id").GetInt32();
    }

    [Given("I escalate the reported incident")]
    [When("I escalate the reported incident")]
    public Task WhenIEscalateTheReportedIncident() =>
        api.WhenIPatch($"/api/incidents/{RequireIncidentId()}/escalate", "{}");

    [Given("I resolve the reported incident")]
    [When("I resolve the reported incident")]
    public Task WhenIResolveTheReportedIncident() =>
        api.WhenIPatch($"/api/incidents/{RequireIncidentId()}/resolve", "{}");

    [Then("the response JSON array contains the reported incident")]
    public void ThenTheResponseJsonArrayContainsTheReportedIncident()
    {
        using var json = JsonDocument.Parse(state.Body!);
        Assert.True(TryFindReportedIncident(json.RootElement, out _), $"The incident {RequireIncidentId()} is not in the response.");
    }

    [Then("the listed reported incident has {string} equal to {string}")]
    public void ThenTheListedReportedIncidentHas(string property, string expected)
    {
        using var json = JsonDocument.Parse(state.Body!);
        Assert.True(TryFindReportedIncident(json.RootElement, out var incident), $"The incident {RequireIncidentId()} is not in the response.");
        Assert.True(incident.TryGetProperty(property, out var value), $"The incident has no property \"{property}\".");
        var actual = value.ValueKind == JsonValueKind.String ? value.GetString() : value.GetRawText();
        Assert.Equal(expected, actual);
    }

    private bool TryFindReportedIncident(JsonElement root, out JsonElement incident)
    {
        var incidentId = RequireIncidentId();
        Assert.Equal(JsonValueKind.Array, root.ValueKind);
        foreach (var item in root.EnumerateArray())
        {
            if (item.GetProperty("id").GetInt32() == incidentId)
            {
                incident = item.Clone();
                return true;
            }
        }

        incident = default;
        return false;
    }

    private int RequireIncidentId() =>
        state.IncidentId ?? throw new InvalidOperationException("No incident was reported.");
}
