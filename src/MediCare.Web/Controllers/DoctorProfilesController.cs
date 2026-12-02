using MediCare.Services.Contracts.Booking;
using MediCare.Services.Fakes;
using MediCare.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

[AllowAnonymous]
public class DoctorProfilesController : Controller
{
    private readonly IDoctorDiscoveryService _discovery;
    private readonly FakeStore _fakeStore;

    public DoctorProfilesController(IDoctorDiscoveryService discovery, FakeStore fakeStore)
    {
        _discovery = discovery;
        _fakeStore = fakeStore;
    }

    public async Task<IActionResult> Profile(int id, CancellationToken ct)
    {
        var result = await _discovery.GetProfileAsync(id, ct);
        if (!result.Success || result.Data is null) return NotFound();

        var account = _fakeStore.Accounts.FirstOrDefault(a => a.DoctorId == id);
        return View(new DoctorProfilePageViewModel(
            result.Data,
            account?.Email,
            account?.Phone,
            account?.LicenseNumber));
    }
}
