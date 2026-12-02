using MediCare.Data.Enums;
using MediCare.Services.Contracts.Accounts;
using MediCare.Services.Contracts.Common;
using MediCare.Services.Contracts.Dtos;

namespace MediCare.Services.Implementations.Accounts;

// Builds the text for each notification type. Malak can extend the wording; everyone else only calls it.
public class NotificationFactory : INotificationFactory
{
    private readonly IClinicClock _clock;
    public NotificationFactory(IClinicClock clock) => _clock = clock;

    public NotificationRequest ForAppointment(NotificationType type, AppointmentDto a, string recipientUserId)
    {
        var when = _clock.ToClinicTime(a.StartUtc).ToString("ddd d MMM, HH:mm");
        var (title, body) = type switch
        {
            NotificationType.AppointmentBooked => ("New booking request", $"{a.PatientName} requested {when} with {a.DoctorName}."),
            NotificationType.AppointmentRescheduled => ("Appointment rescheduled", $"{a.PatientName} moved the visit to {when}. Please confirm the new time."),
            NotificationType.AppointmentConfirmed => ("Appointment confirmed", $"{a.DoctorName} confirmed your visit on {when}."),
            NotificationType.AppointmentRejected => ("Appointment declined", $"{a.DoctorName} could not take your request for {when}. Please pick another time."),
            NotificationType.AppointmentCancelled => ("Appointment cancelled", $"The visit on {when} ({a.BookingReference}) was cancelled."),
            NotificationType.AppointmentReminder => ("Appointment reminder", $"You have a visit with {a.DoctorName} on {when}."),
            _ => ("Notification", $"Update about your appointment on {when}.")
        };
        return new NotificationRequest(recipientUserId, type, title, body, "/Appointments");
    }

    public NotificationRequest ForPrescription(PrescriptionDto p, string recipientUserId) =>
        new(recipientUserId, NotificationType.PrescriptionReady, "Prescription ready", $"Prescription {p.Number} from {p.DoctorName} is available.", "/Prescriptions");
}
