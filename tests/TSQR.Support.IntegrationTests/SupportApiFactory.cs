using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using TSQR.Support.WebApi.Controllers;

namespace TSQR.Support.IntegrationTests;

public sealed class SupportApiFactory(PostgresFixture database) : WebApplicationFactory<HealthController>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Production");
        builder.UseSetting("ConnectionStrings:DefaultConnection", database.ConnectionString);
        builder.UseSetting("Jwt:PublicKeyBase64", database.PublicKeyBase64);
        builder.UseSetting("Jwt:KeyId", PostgresFixture.KeyId);
        builder.UseSetting("Jwt:Issuer", PostgresFixture.Issuer);
        builder.UseSetting("Jwt:Audience", PostgresFixture.Audience);
    }
}
