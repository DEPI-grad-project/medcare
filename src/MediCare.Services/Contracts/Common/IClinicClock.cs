namespace MediCare.Services.Contracts.Common;

// Owner: Natalie (added 1 Dec because the agreed IClinicClock was not in the code yet; Mohamed uses it for slots and reminders).
// The database stores UTC. Doctors' working hours are stored in clinic time (Cairo). Only this class converts between the two,
// and the UI shows ToClinicTime(...) values, never raw UTC.
public interface IClinicClock
{
    DateTime UtcNow { get; }
    TimeZoneInfo Zone { get; }
    DateTime ToClinicTime(DateTime utc);        // Unspecified kind is treated as UTC, as values read from the database are
    DateTime ToUtc(DateTime clinicLocal);       // a time that does not exist (spring-forward gap) moves one hour later
}
