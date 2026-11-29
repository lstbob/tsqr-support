using System.Net;

namespace TSQR.Support.IntegrationTests;

[Collection(IntegrationCollection.Name)]
public sealed class AnonymousEndpointsApiTests(PostgresFixture fixture)
{
    [Theory]
    [InlineData("/api/support/health")]
    [InlineData("/api/uptime/services")]
    [InlineData("/api/uptime/incidents?page=1&pageSize=10")]
    [InlineData("/api/tickets?page=1&pageSize=10")]
    [InlineData("/api/apps")]
    [InlineData("/api/team")]
    [InlineData("/api/content/about-us")]
    public async Task Anonymous_endpoints_answer_without_a_token(string path)
    {
        var response = await fixture.AnonymousClient().GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task An_anonymous_endpoint_answers_a_token_without_a_community_claim()
    {
        var client = PostgresFixture.ClientWith(fixture.Factory, fixture.Tokens.Create(null));

        var response = await client.GetAsync("/api/uptime/incidents?page=1&pageSize=10");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
