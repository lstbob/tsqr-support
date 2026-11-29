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
    public void CommunityId_of_an_anonymous_caller_is_the_default_community()
    {
        Assert.Equal(1, CurrentUserFor(new ClaimsPrincipal(new ClaimsIdentity())).CommunityId);
    }

    private static CurrentUser CurrentUserFor(ClaimsPrincipal user) =>
        new(new HttpContextAccessor { HttpContext = new DefaultHttpContext { User = user } });
}
