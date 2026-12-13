using MediCare.Data.Enums;
using MediCare.Services.Contracts.Admin;
using MediCare.Services.Contracts.Common;
using MediCare.Services.Contracts.Dtos;
using MediCare.Web.Infrastructure;
using MediCare.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

// Owner: Ashraf
[Authorize(Roles = Roles.Admin)]
[Route("Admin/Appointments")]
public class AdminAppointmentsController : Controller
{
    private const int PageSize = 15;
    private readonly IAdminAppointmentService _admin;
    public AdminAppointmentsController(IAdminAppointmentService admin) => _admin = admin;

    // from/to are calendar days (UTC, like the rest of the fake data); "to" includes the whole day.
    [HttpGet("")]
    public async Task<IActionResult> Index(AppointmentStatus? status, DateOnly? from, DateOnly? to, string? q, int page = 1, CancellationToken ct = default)
    {
        var filter = new AppointmentFilter(status,
            from?.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            to?.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            q, page, PageSize);
        var result = await _admin.ListAsync(filter, ct);
        return View(new AdminAppointmentsViewModel(result, status, from, to, q));
    }

    [HttpPost("{id:int}/cancel")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, string? reason, AppointmentStatus? status, DateOnly? from, DateOnly? to, string? q, int page = 1, CancellationToken ct = default)
    {
        var result = await _admin.CancelAsync(id, reason ?? "", User.GetUserId(), ct);
        if (result.Success) TempData.Success("Appointment cancelled. The patient and the doctor were notified.");
        else TempData.Error(result);
        return RedirectToAction(nameof(Index), new { status, from = from?.ToString("yyyy-MM-dd"), to = to?.ToString("yyyy-MM-dd"), q, page });
    }
}
