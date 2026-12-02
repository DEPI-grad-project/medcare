using MediCare.Services.Contracts.Accounts;
using MediCare.Services.Contracts.Admin;
using MediCare.Services.Contracts.Booking;
using MediCare.Services.Contracts.Common;
using MediCare.Services.Contracts.Doctors;
using MediCare.Services.Fakes;
using MediCare.Services.Implementations.Accounts;
using MediCare.Services.Implementations.Booking;
using MediCare.Services.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MediCare.Services.Registration;

// Each owner edits only their own method. When a real service is ready, add it in the "else" branch
// and flip the flag in appsettings. Program.cs only calls these four methods.
public static class ServiceRegistrations
{
    public static IServiceCollection AddFakeStore(this IServiceCollection s) =>
        s.AddSingleton<FakeStore>().AddSingleton<IAppointmentServiceLookup, StoreAppointmentLookup>();

    // Owner: Mohamed. Shared helpers every feature can use.
    public static IServiceCollection AddSharedServices(this IServiceCollection s) =>
        s.AddSingleton<IClinicClock, ClinicClock>();

    // Owner: Mohamed
    public static IServiceCollection AddBookingFeature(this IServiceCollection s, IConfiguration c)
    {
        if (FeatureFlags.UseFake(c, "DoctorDiscovery")) s.AddScoped<IDoctorDiscoveryService, FakeDoctorDiscoveryService>();
        else throw FeatureFlags.NotReady("DoctorDiscovery");
        s.AddSingleton<IAppointmentFactory, AppointmentFactory>();
        // Switch Availability and Appointment together: the real ones need the database (and the Migration).
        if (FeatureFlags.UseFake(c, "Availability")) s.AddScoped<IAvailabilityService, FakeAvailabilityService>();
        else s.AddScoped<IAvailabilityService, AvailabilityService>();
        if (FeatureFlags.UseFake(c, "Appointment")) s.AddScoped<IAppointmentService, FakeAppointmentService>();
        else s.AddScoped<IAppointmentService, AppointmentService>();
        return s;
    }

    // Owner: Leqaa
    public static IServiceCollection AddDoctorsFeature(this IServiceCollection s, IConfiguration c)
    {
        if (FeatureFlags.UseFake(c, "DoctorProfile")) s.AddScoped<IDoctorProfileService, FakeDoctorProfileService>();
        else throw FeatureFlags.NotReady("DoctorProfile");
        if (FeatureFlags.UseFake(c, "WorkingHours")) s.AddScoped<IWorkingHoursService, FakeWorkingHoursService>();
        else throw FeatureFlags.NotReady("WorkingHours");
        if (FeatureFlags.UseFake(c, "MedicalRecord")) s.AddScoped<IMedicalRecordService, FakeMedicalRecordService>();
        else throw FeatureFlags.NotReady("MedicalRecord");
        if (FeatureFlags.UseFake(c, "Prescription")) s.AddScoped<IPrescriptionService, FakePrescriptionService>();
        else throw FeatureFlags.NotReady("Prescription");
        var configured = c["Storage:UploadsPath"];
        var root = string.IsNullOrWhiteSpace(configured) ? Path.Combine(AppContext.BaseDirectory, "uploads") : configured;
        s.AddSingleton<IFileStorage>(_ => new LocalFileStorage(root));
        return s;
    }

    // Owner: Malak
    public static IServiceCollection AddAccountsFeature(this IServiceCollection s, IConfiguration c)
    {
        if (FeatureFlags.UseFake(c, "Account")) s.AddScoped<IAccountService, FakeAccountService>();
        else throw FeatureFlags.NotReady("Account");
        if (FeatureFlags.UseFake(c, "Patient")) s.AddScoped<IPatientService, FakePatientService>();
        else throw FeatureFlags.NotReady("Patient");
        if (FeatureFlags.UseFake(c, "Notification")) s.AddScoped<INotificationService, FakeNotificationService>();
        else throw FeatureFlags.NotReady("Notification");
        // Mohamed replaces the realtime notifier with the SignalR one; Malak replaces the senders with Twilio/SendGrid.
        s.AddScoped<INotificationFactory, NotificationFactory>();
        s.AddScoped<IRealtimeNotifier, LogRealtimeNotifier>();   // the SignalR notifier (Web) replaces this one
        s.AddScoped<ISmsSender, LogSmsSender>();
        s.AddScoped<IEmailSender, LogEmailSender>();
        return s;
    }

    // Owner: Natalie
    public static IServiceCollection AddAdminFeature(this IServiceCollection s, IConfiguration c)
    {
        if (FeatureFlags.UseFake(c, "Specialization")) s.AddScoped<ISpecializationService, FakeSpecializationService>();
        else s.AddScoped<ISpecializationService, MediCare.Services.Admin.SpecializationService>();
        if (FeatureFlags.UseFake(c, "ClinicSettings")) s.AddScoped<IClinicSettingsService, FakeClinicSettingsService>();
        else s.AddScoped<IClinicSettingsService, MediCare.Services.Admin.ClinicSettingsService>();
        if (FeatureFlags.UseFake(c, "Admin")) s.AddScoped<IAdminService, FakeAdminService>();
        else s.AddScoped<IAdminService, MediCare.Services.Admin.AdminService>();
        if (FeatureFlags.UseFake(c, "Report")) s.AddScoped<IReportService, FakeReportService>();
        else s.AddScoped<IReportService, MediCare.Services.Admin.ReportService>();
        return s;
    }
}
