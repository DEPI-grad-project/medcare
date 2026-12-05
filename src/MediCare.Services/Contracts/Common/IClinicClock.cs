namespace MediCare.Services.Contracts.Common;

// The only place that converts between the clinic time zone (Africa/Cairo) and UTC.
// The database stores UTC. Doctors' working hours are stored in clinic time (Cairo).
// The UI shows ToClinicTime(...) values, never raw UTC.
// Merged from Mohamed's version (booking) and Natalie's version (discovery, My care): one interface, one implementation.
public interface IClinicClock
{
    DateTime UtcNow { get; }
    TimeZoneInfo Zone { get; }
    TimeZoneInfo TimeZone => Zone;
    DateTime ToClinicTime(DateTime utc);                       // Unspecified kind is treated as UTC, as values read from the database are
    DateTime ToUtc(DateTime clinicLocal);                      // a time that does not exist (spring-forward gap) moves one hour later
    DateTime ToUtc(DateOnly clinicDate, TimeSpan clinicTime) =>
        ToUtc(clinicDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified) + clinicTime);
    DateOnly ClinicDate(DateTime utc) => DateOnly.FromDateTime(ToClinicTime(utc));
}
