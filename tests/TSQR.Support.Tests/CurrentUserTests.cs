using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using TSQR.Support.WebApi.Security;

namespace TSQR.Support.Tests;

public sealed class CurrentUserTests
{
    [Fact]
    public void CommunityId_comes_from_the_community_id_claim()
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim("community_id", "42")], "Test"));

        Assert.Equal(42, CurrentUserFor(user).CommunityId);
    }

    [Fact]
    public void CommunityId_of_a_caller_without_a_community_claim_is_null()
    {
        Assert.Null(CurrentUserFor(new ClaimsPrincipal(new ClaimsIdentity())).CommunityId);
    }

    [Fact]
    public void A_caller_without_a_community_claim_has_no_community()
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim("sub", Guid.NewGuid().ToString()), new Claim("email", "member@example.org")],
            "Test"));

        int? communityId = CurrentUserFor(user).CommunityId;

        Assert.Null(communityId);
        Assert.NotEqual(1, communityId);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-3")]
    [InlineData("abc")]
    [InlineData("")]
    public void CommunityId_is_null_for_a_zero_or_non_numeric_claim(string raw)
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim("community_id", raw)], "Test"));

        Assert.Null(CurrentUserFor(user).CommunityId);
    }

    [Fact]
    public void ICurrentUser_CommunityId_is_nullable()
    {
        var property = typeof(ICurrentUser).GetProperty(nameof(ICurrentUser.CommunityId));

        Assert.NotNull(property);
        Assert.Equal(typeof(int?), property.PropertyType);
    }

    private static CurrentUser CurrentUserFor(ClaimsPrincipal user) =>
        new(new HttpContextAccessor { HttpContext = new DefaultHttpContext { User = user } });
}
