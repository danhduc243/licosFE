using licos_fe.Auth;

namespace licos_fe.Utilities;

public static class TimeZoneDateTimeHelper
{
    public static DateTime ToUserTime(DateTime value, string? timeZoneId)
    {
        var utcValue = value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };

        if (!UserTimeZoneHelper.TryResolveTimeZoneInfo(timeZoneId, out var timeZoneInfo))
        {
            timeZoneInfo = TimeZoneInfo.Utc;
        }

        var converted = TimeZoneInfo.ConvertTimeFromUtc(utcValue, timeZoneInfo);
        return DateTime.SpecifyKind(converted, DateTimeKind.Unspecified);
    }

    public static DateTime ToUtc(DateTime localWallClockValue, string? timeZoneId)
    {
        if (!UserTimeZoneHelper.TryResolveTimeZoneInfo(timeZoneId, out var timeZoneInfo))
        {
            timeZoneInfo = TimeZoneInfo.Utc;
        }

        var unspecified = DateTime.SpecifyKind(localWallClockValue, DateTimeKind.Unspecified);
        var utc = TimeZoneInfo.ConvertTimeToUtc(unspecified, timeZoneInfo);
        return DateTime.SpecifyKind(utc, DateTimeKind.Utc);
    }

    public static string Format(DateTime value, string? timeZoneId, string format = "yyyy-MM-dd HH:mm")
    {
        return ToUserTime(value, timeZoneId).ToString(format);
    }

    public static string FormatForCurrentUser(
        DateTime value,
        HttpContext? context,
        string format = "yyyy-MM-dd HH:mm")
    {
        var timeZoneId = UserTimeZoneHelper.ResolveUserTimeZone(context);
        return Format(value, timeZoneId, format);
    }

    public static string Format(
        DateTime? value,
        string? timeZoneId,
        string format = "yyyy-MM-dd HH:mm",
        string emptyText = "N/A")
    {
        return value.HasValue
            ? Format(value.Value, timeZoneId, format)
            : emptyText;
    }

    public static string FormatForCurrentUser(
        DateTime? value,
        HttpContext? context,
        string format = "yyyy-MM-dd HH:mm",
        string emptyText = "N/A")
    {
        if (!value.HasValue)
        {
            return emptyText;
        }

        var timeZoneId = UserTimeZoneHelper.ResolveUserTimeZone(context);
        return Format(value.Value, timeZoneId, format);
    }

}
