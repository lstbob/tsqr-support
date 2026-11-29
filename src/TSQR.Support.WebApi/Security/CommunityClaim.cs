using System.Globalization;
using System.Security.Claims;

namespace TSQR.Support.WebApi.Security;

public static class CommunityClaim
{
    public static bool TryGetCommunityId(ClaimsPrincipal user, out int communityId)
    {
        var raw = user.FindFirstValue("communityId")
            ?? user.FindFirstValue("community_id");
        if (int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id) && id > 0)
        {
            communityId = id;
            return true;
        }

        communityId = 0;
        return false;
    }
}
