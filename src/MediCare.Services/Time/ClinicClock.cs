using MediCare.Services.Contracts.Common;

namespace MediCare.Services.Time;

// Owner: Natalie. Clinic time zone is Cairo: "Africa/Cairo" on Linux and macOS, "Egypt Standard Time" on Windows.
public sealed class ClinicClock : IClinicClock
{
    private readonly TimeProvider _time;

    public ClinicClock() : this(TimeProvider.System, FindClinicZone()) { }

    public ClinicClock(TimeProvider time, TimeZoneInfo zone)
    {
        _time = time;
        Zone = zone;
    }

    public TimeZoneInfo Zone { get; }

    public DateTime UtcNow => _time.GetUtcNow().UtcDateTime;

    public DateTime ToClinicTime(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(AsUtc(utc), Zone);

    public DateTime ToUtc(DateTime clinicLocal)
    {
        var unspecified = DateTime.SpecifyKind(clinicLocal, DateTimeKind.Unspecified);
        if (Zone.IsInvalidTime(unspecified)) unspecified = unspecified.AddHours(1);
        return TimeZoneInfo.ConvertTimeToUtc(unspecified, Zone);
    }

    public static TimeZoneInfo FindClinicZone()
    {
        foreach (var id in new[] { "Africa/Cairo", "Egypt Standard Time" })
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
            catch (TimeZoneNotFoundException) { /* try the next id */ }
            catch (InvalidTimeZoneException) { /* try the next id */ }
        }
        throw new InvalidOperationException("The Cairo time zone was not found. Install tzdata (Linux) or use Windows time zone data.");
    }

    private static DateTime AsUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
