using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TSQR.Support.WebApi.Controllers.Dtos;

namespace TSQR.Support.IntegrationTests;

public static class ApiData
{
    public const string TicketDescription = "Integration ticket description.";
    public const string IncidentDescription = "Integration incident description.";
    public const string IncidentTeam = "Platform";
    public const int IncidentDurationMinutes = 90;
    public const int BugReportCategory = 1;
    public const int HighPriority = 3;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static object TicketBody(string subject) => new
    {
        subject,
        category = BugReportCategory,
        description = TicketDescription,
        priority = HighPriority,
    };

    public static object IncidentBody(DateTime occurredOn, string serviceName) => new
    {
        occurredOn,
        serviceName,
        durationMinutes = IncidentDurationMinutes,
        description = IncidentDescription,
        assignedTeam = IncidentTeam,
    };

    public static string UniqueName(string prefix) => $"{prefix} {Guid.NewGuid():N}";

    public static async Task<int> SubmitTicketAsync(HttpClient client, string subject)
    {
        var response = await client.PostAsJsonAsync("/api/tickets", TicketBody(subject));
        await AssertStatusAsync(HttpStatusCode.OK, response);

        var body = await response.Content.ReadFromJsonAsync<SubmitTicketResponse>(Json);
        Assert.NotNull(body);
        Assert.Equal("Open", body.Status);
        return body.Id;
    }

    public static async Task<int> CreateIncidentAsync(HttpClient client, DateTime occurredOn, string serviceName)
    {
        var response = await client.PostAsJsonAsync("/api/incidents", IncidentBody(occurredOn, serviceName));
        await AssertStatusAsync(HttpStatusCode.OK, response);

        var body = await response.Content.ReadFromJsonAsync<CreateIncidentResponse>(Json);
        Assert.NotNull(body);
        return body.Id;
    }

    public static async Task<T> GetAsync<T>(HttpClient client, string url)
    {
        var response = await client.GetAsync(url);
        await AssertStatusAsync(HttpStatusCode.OK, response);

        var body = await response.Content.ReadFromJsonAsync<T>(Json);
        Assert.NotNull(body);
        return body;
    }

    public static async Task AssertStatusAsync(HttpStatusCode expected, HttpResponseMessage response)
    {
        if (response.StatusCode != expected)
        {
            var content = await response.Content.ReadAsStringAsync();
            Assert.Fail($"Expected HTTP {(int)expected} but got {(int)response.StatusCode}: {content}");
        }
    }

    public static DateTime AsUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Local => value.ToUniversalTime(),
        DateTimeKind.Unspecified => DateTime.SpecifyKind(value, DateTimeKind.Utc),
        _ => value,
    };
}
