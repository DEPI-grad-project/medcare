using MediCare.Data.Enums;
using MediCare.Services.Contracts.Accounts;
using MediCare.Services.Contracts.Booking;
using MediCare.Services.Contracts.Common;
using MediCare.Services.Contracts.Dtos;
using MediCare.Web.Infrastructure;
using MediCare.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

// Owner: Natalie. Read-only patient care portal. Day 4 covers upcoming and past appointments.
[Authorize(Roles = Roles.Patient)]
public class MyCareController : Controller
{
    private readonly IPatientService _patients;
    private readonly IAppointmentService _appointments;
    private readonly IClinicClock _clock;
    private readonly ILogger<MyCareController> _log;

    public MyCareController(
        IPatientService patients,
        IAppointmentService appointments,
        IClinicClock clock,
        ILogger<MyCareController> log)
    {
        _patients = patients;
        _appointments = appointments;
        _clock = clock;
        _log = log;
    }

    [HttpGet("/MyCare")]
    public async Task<IActionResult> Index(string? scope = null, AppointmentStatus? status = null, CancellationToken ct = default)
    {
        var normalizedScope = NormalizeScope(scope);

        try
        {
            var profile = User.GetPatientId() is int patientId
                ? await _patients.GetProfileAsync(patientId, ct)
                : await _patients.GetByUserIdAsync(User.GetUserId() ?? "", ct);

            if (!profile.Success || profile.Data is null)
            {
                return View(MyCareIndexViewModel.Failed(
                    profile.ErrorCode == ErrorCodes.NotFound
                        ? "Your patient profile could not be found."
                        : ErrorMessages.For(profile),
                    normalizedScope,
                    status));
            }

            var all = await _appointments.GetForPatientAsync(profile.Data.Id, null, ct);
            var now = _clock.UtcNow;

            var allUpcoming = all.Where(a => IsUpcoming(a, now)).OrderBy(a => a.StartUtc).ToList();
            var allPast = all.Where(a => !IsUpcoming(a, now)).OrderByDescending(a => a.StartUtc).ToList();

            var filteredUpcoming = status is AppointmentStatus st
                ? allUpcoming.Where(a => a.Status == st).ToList()
                : allUpcoming;
            var filteredPast = status is AppointmentStatus st2
                ? allPast.Where(a => a.Status == st2).ToList()
                : allPast;

            return View(new MyCareIndexViewModel(
                profile.Data.FullName,
                filteredUpcoming,
                filteredPast,
                allUpcoming.Count,
                allPast.Count,
                all.Count(a => a.Status == AppointmentStatus.Pending),
                all.Count(a => a.Status == AppointmentStatus.Completed),
                normalizedScope,
                status));
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Failed to load My Care appointments");
            return View(MyCareIndexViewModel.Failed(ErrorMessages.Fallback, normalizedScope, status));
        }
    }

    private static bool IsUpcoming(AppointmentDto appointment, DateTime utcNow) =>
        appointment.StartUtc >= utcNow &&
        appointment.Status is AppointmentStatus.Pending or AppointmentStatus.Confirmed;

    private static string NormalizeScope(string? scope) => scope?.Trim().ToLowerInvariant() switch
    {
        "upcoming" => "upcoming",
        "past" => "past",
        _ => "all"
    };
}
