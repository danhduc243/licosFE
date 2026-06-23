using System.IdentityModel.Tokens.Jwt;

namespace licos_fe.Auth;

public static class UserTimeZoneHelper
{
    public const string TimeZoneCookieName = "user_timezone";

    public static string ResolveUserTimeZone(HttpContext? httpContext)
    {
        if (httpContext is null)
        {
            return "UTC";
        }

        if (httpContext.Request.Cookies.TryGetValue(TimeZoneCookieName, out var cookieTimeZoneId)
            && !string.IsNullOrWhiteSpace(cookieTimeZoneId)
            && TryResolveTimeZoneInfo(cookieTimeZoneId, out var cookieTimeZone))
        {
            return cookieTimeZone.Id;
        }

        var accessToken = AccessTokenCookieHelper.GetValidAccessToken(httpContext);
        var tokenTimeZoneId = ReadTimeZoneIdFromAccessToken(accessToken);
        if (!string.IsNullOrWhiteSpace(tokenTimeZoneId) && TryResolveTimeZoneInfo(tokenTimeZoneId, out var tokenTimeZone))
        {
            return tokenTimeZone.Id;
        }

        return "UTC";
    }

    public static bool TryResolveTimeZoneInfo(string? timeZoneId, out TimeZoneInfo timeZoneInfo)
    {
        if (string.IsNullOrWhiteSpace(timeZoneId))
        {
            timeZoneInfo = TimeZoneInfo.Utc;
            return true;
        }

        var candidate = timeZoneId.Trim();
        if (TryFindTimeZoneInfo(candidate, out timeZoneInfo))
        {
            return true;
        }

        timeZoneInfo = TimeZoneInfo.Utc;
        return false;
    }

    public static string FormatTimeZoneLabel(string? timeZoneId)
    {
        return string.IsNullOrWhiteSpace(timeZoneId) ? "UTC" : timeZoneId.Trim();
    }

    private static string? ReadTimeZoneIdFromAccessToken(string? accessToken)
    {
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            return null;
        }

        try
        {
            var jwt = new JwtSecurityTokenHandler().ReadJwtToken(accessToken);
            return jwt.Claims.FirstOrDefault(x => x.Type == "tz")?.Value;
        }
        catch
        {
            return null;
        }
    }

    private static bool TryFindTimeZoneInfo(string timeZoneId, out TimeZoneInfo timeZoneInfo)
    {
        try
        {
            timeZoneInfo = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
            return true;
        }
        catch (TimeZoneNotFoundException)
        {
            if (TimeZoneInfo.TryConvertIanaIdToWindowsId(timeZoneId, out var windowsId))
            {
                try
                {
                    timeZoneInfo = TimeZoneInfo.FindSystemTimeZoneById(windowsId);
                    return true;
                }
                catch (TimeZoneNotFoundException)
                {
                    // Continue to next fallback.
                }
            }

            if (TimeZoneInfo.TryConvertWindowsIdToIanaId(timeZoneId, out var ianaId))
            {
                try
                {
                    timeZoneInfo = TimeZoneInfo.FindSystemTimeZoneById(ianaId);
                    return true;
                }
                catch (TimeZoneNotFoundException)
                {
                    // Continue to final fallback.
                }
            }
        }
        catch (InvalidTimeZoneException)
        {
            // Ignore and return false below.
        }

        timeZoneInfo = TimeZoneInfo.Utc;
        return false;
    }
}
