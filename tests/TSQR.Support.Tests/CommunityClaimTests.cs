using System.Security.Claims;
using TSQR.Support.WebApi.Security;

namespace TSQR.Support.Tests;

public sealed class CommunityClaimTests
{
    [Theory]
    [InlineData("community_id", "42", true, 42)]
    [InlineData("communityId", "7", true, 7)]
    [InlineData(null, null, false, 0)]
    [InlineData("community_id", "0", false, 0)]
    [InlineData("community_id", "-3", false, 0)]
    [InlineData("community_id", "abc", false, 0)]
    public void TryGetCommunityId_accepts_only_a_positive_integer_claim(
        string? claimType,
        string? claimValue,
        bool expectedFound,
        int expectedId)
    {
        var claims = claimType is null ? [] : new[] { new Claim(claimType, claimValue!) };
        var user = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));

        var found = CommunityClaim.TryGetCommunityId(user, out var communityId);

        Assert.Equal(expectedFound, found);
        Assert.Equal(expectedId, communityId);
    }
}
