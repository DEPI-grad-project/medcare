using MediCare.Data.Enums;
using MediCare.Services.Contracts.Common;
using MediCare.Services.Contracts.Dtos;

namespace MediCare.Services.Fakes;

// In-memory demo data shared by all Fakes (singleton). Replaced feature by feature as real services arrive.
public class FakeStore
{
    public object Lock { get; } = new();
    public List<SpecializationDto> Specs { get; } = new();
    public List<DoctorProfileDto> Doctors { get; } = new();
    public Dictionary<int, ScheduleDto> Schedules { get; } = new();
    public List<PatientProfileDto> Patients { get; } = new();
    public List<FakeAccountRecord> Accounts { get; } = new();
    public List<AppointmentDto> Appointments { get; } = new();
    public List<(string UserId, NotificationDto Item)> Notifications { get; } = new();
    public Dictionary<string, NotificationPreferenceDto> Preferences { get; } = new();
    public List<MedicalRecordDto> Records { get; } = new();
    public List<PrescriptionDto> Prescriptions { get; } = new();
    public Dictionary<int, byte[]> Documents { get; } = new();
    public ClinicSettingsDto Settings { get; set; } = new("MediCare Clinic", 30, 24, true, true, true, true);
    public int NextId = 1000;

    public FakeStore()
    {
        foreach (var (id, name) in new[] { (1, "Cardiology"), (2, "Dermatology"), (3, "Pediatrics"), (4, "Orthopedics") })
            Specs.Add(new SpecializationDto(id, name, 0));

        void Doc(int id, string name, int spec, string city, decimal fee, DoctorStatus st = DoctorStatus.Approved) =>
            Doctors.Add(new DoctorProfileDto(id, "doc-user-" + id, name, spec, Specs[spec - 1].Name, city, "Mansoura University Hospital",
                "Experienced specialist offering in-clinic visits and follow-up reviews.", fee, 30, st, 8 + id));
        Doc(1, "Dr. Salma Hassan", 1, "Mansoura", 450);
        Doc(2, "Dr. Nour El-Din", 3, "Mansoura", 300);
        Doc(3, "Dr. Hana Mostafa", 2, "Mansoura", 320);
        Doc(4, "Dr. Youssef Adel", 1, "Cairo", 550);
        Doc(5, "Dr. Omar Nabil", 2, "Cairo", 350);
        Doc(6, "Dr. Mariam Fathy", 4, "Alexandria", 500);
        Doc(7, "Dr. Karim Zaki", 4, "Cairo", 600, DoctorStatus.Pending);   // waiting for admin approval

        var week = new List<DayHoursDto>();
        foreach (var d in new[] { DayOfWeek.Sunday, DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday })
            week.Add(new DayHoursDto(d, TimeSpan.FromHours(9), TimeSpan.FromHours(17), false));
        week.Add(new DayHoursDto(DayOfWeek.Friday, TimeSpan.Zero, TimeSpan.Zero, true));
        week.Add(new DayHoursDto(DayOfWeek.Saturday, TimeSpan.Zero, TimeSpan.Zero, true));
        foreach (var d in Doctors) Schedules[d.Id] = new ScheduleDto(d.Id, 30, week, new List<VacationDto>());

        void Pat(int id, string name, string blood, string? allergy, bool active = true) =>
            Patients.Add(new PatientProfileDto(id, "pat-user-" + id, name, name.Split(' ')[0].ToLower() + "@example.com",
                "+20 100 000 00" + id.ToString("00"), new DateOnly(1990 + id, 3, 12), blood, allergy, null, active));
        Pat(1, "Ahmed Mansour", "A+", "Penicillin");
        Pat(2, "Lisa Holloway", "A-", "Latex");
        Pat(3, "Diane Cruz", "A+", "Penicillin");
        Pat(4, "Jakub Tucker", "B+", null);
        Pat(5, "Tiffany Fowler", "O+", null);
        Pat(6, "Andre Merritt", "A-", "Latex", false);

        // Demo-only credentials for the temporary Login page.
        Accounts.Add(new FakeAccountRecord("dev-patient", "Ahmed Mansour", "ahmed@example.com", "+20 100 000 0001",
            Roles.Patient, FakePasswordHasher.Hash("Patient123!"), PatientId: 1));
        Accounts.Add(new FakeAccountRecord("dev-doctor", "Dr. Salma Hassan", "salma@example.com", "+20 100 000 0002",
            Roles.Doctor, FakePasswordHasher.Hash("Doctor123!"), DoctorId: 1, LicenseNumber: "EG-MED-1001"));
        Accounts.Add(new FakeAccountRecord("dev-admin", "MediCare Admin", "admin@medicare.test", "+20 100 000 0003",
            Roles.Admin, FakePasswordHasher.Hash("Admin123!")));
        Accounts.Add(new FakeAccountRecord("doc-user-7", "Dr. Karim Zaki", "karim@example.com", "+20 100 000 0007",
            Roles.Doctor, FakePasswordHasher.Hash("Karim123!"), DoctorId: 7, LicenseNumber: "EG-MED-2007"));

        var day = DateTime.UtcNow.Date.AddDays(1);
        void Appt(int id, int doc, int pat, int dayOffset, int hour, AppointmentStatus st, string reason)
        {
            var d = Doctors[doc - 1]; var p = Patients[pat - 1]; var start = day.AddDays(dayOffset).AddHours(hour);
            Appointments.Add(new AppointmentDto(id, "MC-" + (10000 + id), d.Id, d.FullName, d.Specialty, p.Id, p.FullName,
                start, start.AddMinutes(30), st, AppointmentType.Consultation, reason, d.Fee));
        }
        Appt(1, 1, 1, 0, 10, AppointmentStatus.Confirmed, "Blood pressure review");
        Appt(2, 2, 1, 5, 13, AppointmentStatus.Pending, "Routine check");
        Appt(3, 1, 2, 0, 11, AppointmentStatus.Pending, "Chest discomfort");
        Appt(4, 1, 3, 1, 9, AppointmentStatus.Pending, "ECG review");
        Appt(5, 1, 4, 2, 11, AppointmentStatus.Confirmed, "Follow-up");
        Appt(6, 3, 5, -5, 12, AppointmentStatus.Completed, "Skin allergy");
        Appt(7, 5, 6, -3, 10, AppointmentStatus.Cancelled, "Consultation");

        foreach (var p in Patients) Preferences["pat-user-" + p.Id] = new NotificationPreferenceDto(true, true, true, true);
        Notifications.Add(("pat-user-1", new NotificationDto(1, NotificationType.AppointmentConfirmed, "Appointment confirmed",
            "Dr. Salma Hassan confirmed your visit.", null, false, DateTime.UtcNow.AddMinutes(-2))));
        Notifications.Add(("dev-doctor", new NotificationDto(2, NotificationType.AppointmentBooked, "New booking request",
            "A patient requested a new appointment.", null, false, DateTime.UtcNow.AddMinutes(-10))));
        RefreshSpecCounts();
    }

    public void RefreshSpecCounts()
    {
        for (var i = 0; i < Specs.Count; i++)
            Specs[i] = Specs[i] with { DoctorCount = Doctors.Count(d => d.SpecializationId == Specs[i].Id) };
    }
}
