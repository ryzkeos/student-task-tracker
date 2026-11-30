using System.Globalization;

namespace StudentTaskTracker.Services;

public class AppClock
{
    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    public TimeZoneInfo Zone { get; }

    public AppClock(IConfiguration configuration)
    {
        var id = configuration["App:TimeZoneId"] ?? "Asia/Manila";
        try
        {
            Zone = TimeZoneInfo.FindSystemTimeZoneById(id);
        }
        catch (Exception)
        {
            Zone = TimeZoneInfo.Utc;
        }
    }

    public DateTime NowUtc => DateTime.UtcNow;

    public DateTime ToLocal(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zone);

    public DateTime ToUtc(DateTime local) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), Zone);

    public DateTime TodayLocal => ToLocal(DateTime.UtcNow).Date;

    public string Date(DateTime? utc) =>
        utc is null ? "Not Set" : ToLocal(utc.Value).ToString("MMM d, yyyy", Culture);

    public string DateTimeText(DateTime? utc) =>
        utc is null ? "Not Set" : ToLocal(utc.Value).ToString("MMM d, yyyy h:mm tt", Culture);

    public string DateText(DateOnly date) => date.ToString("MMM d, yyyy", Culture);

    public string Time(TimeOnly time) => time.ToString("h:mm tt", Culture);

    public string Number(double? value) =>
        value is null ? "Not Set" : value.Value.ToString("0.##", Culture);
}
