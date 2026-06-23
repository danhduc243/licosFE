using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace licos_fe.Auth;

public static class UserRoleHelper
{
    private static readonly string[] RoleClaimTypes =
    [
        ClaimTypes.Role,
        "role",
        "roles",
        "http://schemas.microsoft.com/ws/2008/06/identity/claims/role"
    ];

    public static IReadOnlyCollection<string> GetRoles(HttpContext httpContext)
    {
        if (!httpContext.Request.Cookies.TryGetValue(AccessTokenCookieHelper.AccessTokenCookieName, out var accessToken)
            || string.IsNullOrWhiteSpace(accessToken))
        {
            return [];
        }

        try
        {
            var jwt = new JwtSecurityTokenHandler().ReadJwtToken(accessToken);

            return jwt.Claims
                .Where(claim => RoleClaimTypes.Contains(claim.Type, StringComparer.OrdinalIgnoreCase))
                .Select(claim => claim.Value)
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Select(value => value.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }
        catch
        {
            return [];
        }
    }

    public static bool HasRole(HttpContext httpContext, string roleCode)
    {
        if (string.IsNullOrWhiteSpace(roleCode))
        {
            return false;
        }

        var normalizedRole = roleCode.Trim();
        return GetRoles(httpContext).Contains(normalizedRole, StringComparer.OrdinalIgnoreCase);
    }

    public static bool HasAnyRole(HttpContext httpContext, params string[] roleCodes)
    {
        var roles = GetRoles(httpContext);
        return roleCodes.Any(roleCode =>
            !string.IsNullOrWhiteSpace(roleCode)
            && roles.Contains(roleCode.Trim(), StringComparer.OrdinalIgnoreCase));
    }
}
