using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using TSQR.Common.Authorization;
using TSQR.Support.Application.Queries;
using TSQR.Support.Domain;
using TSQR.Support.Infrastructure.Dapper;

namespace TSQR.Support.IntegrationTests;

[Collection(IntegrationCollection.Name)]
public sealed class ConcurrencyApiTests(PostgresFixture fixture)
{
    [Fact]
    public async Task A_stale_incident_version_causes_a_conflict()
    {
        var communityId = PostgresFixture.NextCommunityId();
        var staff = fixture.StaffClient(communityId);
        var id = await ApiData.CreateIncidentAsync(
            staff, new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc), ApiData.UniqueName("Stale"));

        await using var staleFactory = fixture.Factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                var descriptor = services.Single(d => d.ServiceType == typeof(IIncidentRepository));
                services.Remove(descriptor);
                services.AddScoped<IIncidentRepository>(sp =>
                    new StaleReadIncidentRepository(
                        new IncidentRepository(sp.GetRequiredService<ISqlUnitOfWork>()),
                        fixture.ConnectionString));
            }));
        var staleClient = PostgresFixture.ClientWith(
            staleFactory, fixture.Tokens.Create(communityId, Permissions.SupportManage));

        var response = await staleClient.PatchAsync($"/api/incidents/{id}/escalate", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.EndsWith("json", response.Content.Headers.ContentType?.MediaType);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Concurrency conflict", problem.RootElement.GetProperty("title").GetString());
        Assert.Equal(409, problem.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("Incidents", problem.RootElement.GetProperty("entity").GetString());

        var incidents = await ApiData.GetAsync<List<IncidentDto>>(staff, "/api/uptime/incidents?page=1&pageSize=50");
        var stored = Assert.Single(incidents, i => i.Id == id);
        Assert.Equal("Investigating", stored.Status);
    }

    [Fact]
    public async Task Escalate_incident_without_a_concurrent_change_returns_200()
    {
        var communityId = PostgresFixture.NextCommunityId();
        var staff = fixture.StaffClient(communityId);
        var id = await ApiData.CreateIncidentAsync(
            staff, new DateTime(2026, 2, 2, 0, 0, 0, DateTimeKind.Utc), ApiData.UniqueName("Fresh"));

        var response = await staff.PatchAsync($"/api/incidents/{id}/escalate", null);

        await ApiData.AssertStatusAsync(HttpStatusCode.OK, response);
        var incidents = await ApiData.GetAsync<List<IncidentDto>>(staff, "/api/uptime/incidents?page=1&pageSize=50");
        var stored = Assert.Single(incidents, i => i.Id == id);
        Assert.Equal("Ongoing", stored.Status);
    }
}
