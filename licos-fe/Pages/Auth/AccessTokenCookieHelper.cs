using System.IdentityModel.Tokens.Jwt;

namespace licos_fe.Auth;

public static class AccessTokenCookieHelper
{
    public const string AccessTokenCookieName = "access_token";
    private static readonly TimeSpan ExpirationLeeway = TimeSpan.FromSeconds(30);

    public static string? GetValidAccessToken(HttpContext httpContext)
    {
        if (!httpContext.Request.Cookies.TryGetValue(AccessTokenCookieName, out var accessToken)
            || string.IsNullOrWhiteSpace(accessToken))
        {
            return null;
        }

        if (!IsTokenUsable(accessToken))
        {
            httpContext.Response.Cookies.Delete(AccessTokenCookieName);
            return null;
        }

        return accessToken;
    }

    public static bool IsTokenUsable(string? accessToken)
    {
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            return false;
        }

        try
        {
            var jwt = new JwtSecurityTokenHandler().ReadJwtToken(accessToken);
            return jwt.ValidTo > DateTime.UtcNow.Add(ExpirationLeeway);
        }
        catch
        {
            return false;
        }
    }
}
