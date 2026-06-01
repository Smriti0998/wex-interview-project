using System.Security.Claims;

namespace WexPurchaseExchange.Api.Services;

public sealed class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public string UserId
    {
        get
        {
            var context = httpContextAccessor.HttpContext;
            var authenticatedUser =
                context?.User.FindFirst("sub")?.Value
                ?? context?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? context?.User.Identity?.Name;

            if (!string.IsNullOrWhiteSpace(authenticatedUser))
            {
                return authenticatedUser.Trim();
            }

            if (context?.Request.Headers.TryGetValue("X-User-Id", out var header) == true &&
                !string.IsNullOrWhiteSpace(header.ToString()))
            {
                return header.ToString().Trim();
            }

            return "system";
        }
    }
}
