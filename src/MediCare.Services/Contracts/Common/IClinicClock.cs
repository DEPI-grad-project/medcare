namespace MediCare.Services.Contracts.Common;

// The only place that converts between the clinic time zone (Africa/Cairo) and UTC.
// Database values are UTC. Doctor working hours are stored in clinic local time.
public interface IClinicClock
{
    DateTime UtcNow { get; }
    TimeZoneInfo TimeZone { get; }
    DateTime ToUtc(DateOnly clinicDate, TimeSpan clinicTime);
    DateTime ToClinicTime(DateTime utc);
    DateOnly ClinicDate(DateTime utc);
}
