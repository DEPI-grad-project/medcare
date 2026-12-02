using MediCare.Services.Contracts.Common;
using Microsoft.Extensions.Configuration;

namespace MediCare.Services.Infrastructure;

public class ClinicClock : IClinicClock
{
    public ClinicClock(IConfiguration config) => TimeZone = Find(config["Clinic:TimeZone"] ?? "Africa/Cairo");

    public TimeZoneInfo TimeZone { get; }
    public DateTime UtcNow => DateTime.UtcNow;

    // IANA id on Linux/Azure Linux, Windows id as fallback, UTC as the last resort.
    private static TimeZoneInfo Find(string id)
    {
        foreach (var candidate in new[] { id, "Africa/Cairo", "Egypt Standard Time" })
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById(candidate); } catch (TimeZoneNotFoundException) { } catch (InvalidTimeZoneException) { }
        }
        return TimeZoneInfo.Utc;
    }

    public DateTime ToUtc(DateOnly clinicDate, TimeSpan clinicTime)
    {
        var local = clinicDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified) + clinicTime;
        if (TimeZone.IsInvalidTime(local)) local = local.AddHours(1);   // spring-forward gap
        return TimeZoneInfo.ConvertTimeToUtc(local, TimeZone);
    }

    public DateTime ToClinicTime(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), TimeZone);
    public DateOnly ClinicDate(DateTime utc) => DateOnly.FromDateTime(ToClinicTime(utc));
}
