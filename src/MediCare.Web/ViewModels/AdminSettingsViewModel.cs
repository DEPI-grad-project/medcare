using MediCare.Services.Contracts.Dtos;

namespace MediCare.Web.ViewModels;

// Owner: Ashraf
public record AdminSettingsViewModel(IReadOnlyList<SpecializationDto> Specializations, ClinicSettingsForm Settings);

// Form binding for ClinicSettingsDto (checkboxes post nothing when unticked, so bools default to false).
public class ClinicSettingsForm
{
    public string ClinicName { get; set; } = "";
    public int DefaultSlotMinutes { get; set; } = 30;
    public int ReminderHours { get; set; } = 24;
    public bool SmsEnabled { get; set; }
    public bool EmailEnabled { get; set; }
    public bool ApproveDoctorsManually { get; set; }
    public bool AllowDarkMode { get; set; }

    public static ClinicSettingsForm From(ClinicSettingsDto d) => new()
    {
        ClinicName = d.ClinicName, DefaultSlotMinutes = d.DefaultSlotMinutes, ReminderHours = d.ReminderHours, SmsEnabled = d.SmsEnabled,
        EmailEnabled = d.EmailEnabled, ApproveDoctorsManually = d.ApproveDoctorsManually, AllowDarkMode = d.AllowDarkMode
    };

    public ClinicSettingsDto ToDto() =>
        new(ClinicName ?? "", DefaultSlotMinutes, ReminderHours, SmsEnabled, EmailEnabled, ApproveDoctorsManually, AllowDarkMode);
}
