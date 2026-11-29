using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;
using TSQR.Common.Authorization;
using TSQR.Support.WebApi.Controllers;

namespace TSQR.Support.IntegrationTests;

public sealed class PostgresFixture : IAsyncLifetime
{
    public const string KeyId = "tsqr-test-v1";
    public const string Issuer = "tsqr-autheo";
    public const string Audience = "tsqr-support";
    public const string Database = "tsqr_support";

    private static int _communityCounter = 10000;

    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:16-alpine")
        .WithDatabase(Database)
        .Build();

    private readonly RSA _signingKey = RSA.Create(2048);

    public string ConnectionString => _container.GetConnectionString();

    public string PublicKeyBase64 =>
        Convert.ToBase64String(Encoding.UTF8.GetBytes(_signingKey.ExportSubjectPublicKeyInfoPem()));

    public SupportApiFactory Factory { get; private set; } = null!;

    public TestTokenFactory Tokens { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        await InfraScripts.ApplyAsync(_container);

        Tokens = new TestTokenFactory(_signingKey, KeyId, Issuer, Audience);
        Factory = new SupportApiFactory(this);
    }

    public async Task DisposeAsync()
    {
        if (Factory is not null)
            await Factory.DisposeAsync();
        await _container.DisposeAsync();
        _signingKey.Dispose();
    }

    public Task ReapplyScriptsAsync() => InfraScripts.ApplyAsync(_container);

    public static int NextCommunityId() => Interlocked.Increment(ref _communityCounter);

    public HttpClient MemberClient(int communityId) =>
        ClientWith(Factory, Tokens.Create(communityId));

    public HttpClient StaffClient(int communityId) =>
        ClientWith(Factory, Tokens.Create(communityId, Permissions.SupportManage));

    public HttpClient AnonymousClient() => Factory.CreateClient();

    public static HttpClient ClientWith(WebApplicationFactory<HealthController> factory, string token)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}
