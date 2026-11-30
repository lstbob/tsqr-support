using System.Text.Json;

namespace TSQR.Support.E2E.Support;

public sealed class ScenarioState
{
    public HttpClient Api { get; set; } = null!;

    public HttpResponseMessage? Response { get; set; }

    public string? Body { get; set; }

    public JsonDocument? Json { get; set; }

    public string? AccessToken { get; set; }

    public int? TicketId { get; set; }

    public int? IncidentId { get; set; }

    public List<int> RememberedTicketIds { get; } = new();
}
