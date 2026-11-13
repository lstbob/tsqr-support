using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace TSQR.Support.WebApi.Security;

public interface ICurrentUser
{
    bool IsAuthenticated { get; }
    Guid? UserId { get; }
    string? Email { get; }
    int CommunityId { get; }
}

/// <summary>
/// Reads the caller identity from the validated JWT. <c>sub</c> is the
/// canonical cross-service identity (<c>MemberId == User.Id == Sub</c>); the
/// retired <c>mbr</c> claim is never read. Tokens that do not carry a
/// <c>communityId</c> claim fall back to the single-community default.
/// </summary>
public sealed class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal User => accessor.HttpContext?.User ?? new ClaimsPrincipal();

    public bool IsAuthenticated => User.Identity?.IsAuthenticated == true;

    public Guid? UserId
    {
        get
        {
            var raw = User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(raw, out var id) ? id : null;
        }
    }

    public string? Email =>
        User.FindFirstValue(ClaimTypes.Email)
        ?? User.FindFirstValue(JwtRegisteredClaimNames.Email);

    public int CommunityId
    {
        get
        {
            var raw = User.FindFirstValue("communityId")
                ?? User.FindFirstValue("community_id");
            return int.TryParse(raw, out var id) && id > 0 ? id : 1;
        }
    }
}
