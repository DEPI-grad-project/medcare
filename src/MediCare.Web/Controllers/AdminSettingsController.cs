using MediCare.Services.Contracts.Admin;
using MediCare.Services.Contracts.Common;
using MediCare.Web.Infrastructure;
using MediCare.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

// Owner: Ashraf. Specializations and clinic settings (prototype: Admin > Settings).
[Authorize(Roles = Roles.Admin)]
[Route("Admin/Settings")]
public class AdminSettingsController : Controller
{
    private readonly ISpecializationService _specs;
    private readonly IClinicSettingsService _settings;
    private readonly ILogger<AdminSettingsController> _log;

    public AdminSettingsController(ISpecializationService specs, IClinicSettingsService settings, ILogger<AdminSettingsController> log)
    {
        _specs = specs;
        _settings = settings;
        _log = log;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var form = TempData.Peek("Settings.Form") is string json
            ? System.Text.Json.JsonSerializer.Deserialize<ClinicSettingsForm>(json)!   // keep what the admin typed after a failed save
            : ClinicSettingsForm.From(await _settings.GetAsync(ct));
        TempData.Remove("Settings.Form");
        return View(new AdminSettingsViewModel(await _specs.ListAsync(ct), form));
    }

    [HttpPost("specializations")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddSpecialization(string? name, CancellationToken ct)
    {
        var result = await _specs.AddAsync(name ?? "", ct);
        if (result.Success)
        {
            _log.LogInformation("Admin {AdminUserId} {AdminAction} specialization {SpecializationId}", User.GetUserId(), "Add", result.Data);
            TempData.Success("Specialization added");
        }
        else TempData.Error(result);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("specializations/{id:int}/remove")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveSpecialization(int id, CancellationToken ct)
    {
        var result = await _specs.RemoveAsync(id, ct);
        if (result.Success)
        {
            _log.LogInformation("Admin {AdminUserId} {AdminAction} specialization {SpecializationId}", User.GetUserId(), "Remove", id);
            TempData.Success("Specialization removed");
        }
        else TempData.Error(result);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(ClinicSettingsForm form, CancellationToken ct)
    {
        var result = await _settings.SaveAsync(form.ToDto(), ct);
        if (result.Success)
        {
            _log.LogInformation("Admin {AdminUserId} {AdminAction} clinic settings", User.GetUserId(), "Save");
            TempData.Success("Settings saved");
        }
        else
        {
            TempData.Error(result);
            TempData["Settings.Form"] = System.Text.Json.JsonSerializer.Serialize(form);
        }
        return RedirectToAction(nameof(Index));
    }
}
