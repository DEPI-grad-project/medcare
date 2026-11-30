namespace MediCare.Services.Contracts.Dtos;

// Owner: Natalie
public record SpecializationDto(int Id, string Name, int DoctorCount);
public record ClinicSettingsDto(string ClinicName, int DefaultSlotMinutes, int ReminderHours, bool SmsEnabled, bool EmailEnabled, bool ApproveDoctorsManually, bool AllowDarkMode);
public record DashboardSummaryDto(int Appointments, int ActiveDoctors, int Patients, decimal Revenue, int PendingDoctors);
public record MonthlyPoint(int Month, int Count, decimal Revenue);
public record NamedCount(string Name, int Count);
