using MediCare.Services.Contracts.Accounts;
using MediCare.Services.Contracts.Dtos;
using MediCare.Web.Infrastructure;
using MediCare.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

[Authorize]
public sealed class NotificationsController : Controller
{
    private readonly INotificationService _notifications;
    public NotificationsController(INotificationService notifications) => _notifications = notifications;

    [HttpGet]
    public async Task<IActionResult> Index(MediCare.Data.Enums.NotificationType? type, bool unreadOnly = false, int page = 1, CancellationToken ct = default)
    {
        var userId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(userId)) return Forbid();
        var result = await _notifications.GetInboxAsync(userId, new NotificationFilter(type, unreadOnly, page, 20), ct);
        return View(new NotificationInboxViewModel(result, type, unreadOnly));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkRead(int id, MediCare.Data.Enums.NotificationType? type, bool unreadOnly, int page = 1, CancellationToken ct = default)
    {
        var userId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(userId)) return Forbid();
        await _notifications.MarkReadAsync(userId, id, ct);
        return RedirectToAction(nameof(Index), new { type, unreadOnly, page });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllRead(MediCare.Data.Enums.NotificationType? type, bool unreadOnly, CancellationToken ct = default)
    {
        var userId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(userId)) return Forbid();
        await _notifications.MarkAllReadAsync(userId, ct);
        TempData.Success("All notifications were marked as read.");
        return RedirectToAction(nameof(Index), new { type, unreadOnly });
    }

    [HttpGet]
    public async Task<IActionResult> Preferences(string? returnUrl, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(userId)) return Forbid();
        var preferences = await _notifications.GetPreferencesAsync(userId, ct);
        var model = NotificationPreferencesEditViewModel.From(preferences);
        model.ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : null;
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Preferences(NotificationPreferencesEditViewModel model, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(userId)) return Forbid();
        if (!ModelState.IsValid) return View(model);
        await _notifications.SetPreferencesAsync(userId,
            new NotificationPreferenceDto(model.Sms, model.Email, model.Reminder, model.InApp), ct);
        TempData.Success("Notification preferences were saved.");
        if (Url.IsLocalUrl(model.ReturnUrl)) return LocalRedirect(model.ReturnUrl!);
        return RedirectToAction(nameof(Preferences));
    }

    [HttpGet]
    public async Task<IActionResult> UnreadCount(CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();
        return Json(new { count = await _notifications.UnreadCountAsync(userId, ct) });
    }
}
