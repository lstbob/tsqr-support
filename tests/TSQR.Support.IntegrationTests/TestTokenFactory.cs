using System.Globalization;
using System.Security.Cryptography;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace TSQR.Support.IntegrationTests;

public sealed class TestTokenFactory(RSA signingKey, string keyId, string issuer, string audience)
{
    public const string DefaultEmail = "member@example.org";

    public string Create(int? communityId, params string[] permissions) =>
        Create(signingKey, Guid.NewGuid(), DefaultEmail, communityId, permissions);

    public string CreateFor(Guid subject, string email, int? communityId, params string[] permissions) =>
        Create(signingKey, subject, email, communityId, permissions);

    public string CreateWithKey(RSA otherKey, int? communityId, params string[] permissions) =>
        Create(otherKey, Guid.NewGuid(), DefaultEmail, communityId, permissions);

    private string Create(RSA key, Guid subject, string email, int? communityId, string[] permissions)
    {
        var claims = new Dictionary<string, object>
        {
            ["sub"] = subject.ToString(),
            ["email"] = email,
        };
        if (communityId is not null)
            claims["community_id"] = communityId.Value.ToString(CultureInfo.InvariantCulture);
        if (permissions.Length > 0)
            claims["permission"] = permissions;

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            Expires = DateTime.UtcNow.AddHours(1),
            SigningCredentials = new SigningCredentials(
                new RsaSecurityKey(key) { KeyId = keyId },
                SecurityAlgorithms.RsaSha256),
            Claims = claims,
        };

        return new JsonWebTokenHandler().CreateToken(descriptor);
    }
}
