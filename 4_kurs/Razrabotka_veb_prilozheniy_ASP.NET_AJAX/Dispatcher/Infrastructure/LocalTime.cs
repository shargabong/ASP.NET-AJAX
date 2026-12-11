namespace Dispatcher.Infrastructure;

public static class LocalTime
{
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.Local;

    // В базу пишем UTC
    public static DateTime Now => DateTime.UtcNow;

    public static DateTime ToLocal(DateTime utc) =>
        DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zone),
            DateTimeKind.Unspecified);

    public static string ToLocalString(DateTime utc, string format) =>
        ToLocal(utc).ToString(format);
}
