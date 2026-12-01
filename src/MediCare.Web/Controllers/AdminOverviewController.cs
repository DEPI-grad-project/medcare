using MediCare.Data.Enums;
using MediCare.Services.Contracts.Admin;
using MediCare.Services.Contracts.Common;
using MediCare.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

// Owner: Ashraf. Clinic overview (prototype: Admin > Analytics). Charts load from /api/admin/reports/*.
[Authorize(Roles = Roles.Admin)]
[Route("Admin/Overview")]
public class AdminOverviewController : Controller
{
    private readonly IAdminService _admin;
    private readonly IReportService _reports;
    private readonly IAdminDoctorService _doctors;

    public AdminOverviewController(IAdminService admin, IReportService reports, IAdminDoctorService doctors)
    {
        _admin = admin;
        _reports = reports;
        _doctors = doctors;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(int? year, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var years = Enumerable.Range(0, 3).Select(i => now.Year - i).ToList();
        var y = year is int v && years.Contains(v) ? v : now.Year;
        var thisMonth = (await _reports.MonthlyAppointmentsAsync(now.Year, ct))[now.Month - 1].Count;
        var pending = await _doctors.ListAsync(DoctorStatus.Pending, null, ct);
        return View(new AdminOverviewViewModel(y, years, y == now.Year, thisMonth, await _admin.GetSummaryAsync(ct), pending));
    }
}
