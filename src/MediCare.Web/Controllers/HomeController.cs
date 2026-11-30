
using MediCare.Services.Contracts.Admin;
using MediCare.Services.Contracts.Booking;
using MediCare.Services.Contracts.Common;
using MediCare.Services.Contracts.Dtos;
using MediCare.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

// Owner: Mohamed. Thin controller: HTTP handling only, business rules live in the services.
[AllowAnonymous]
public class HomeController : Controller
{
    private readonly IDoctorDiscoveryService _discovery;
    private readonly ISpecializationService _specs;

    public HomeController(
        IDoctorDiscoveryService discovery,
        ISpecializationService specs)
    {
        _discovery = discovery;
        _specs = specs;
    }

    public async Task<IActionResult> Index(
        DoctorFilter filter,
        CancellationToken ct)
    {
        var result = await _discovery.SearchAsync(filter, ct);
        var specializations = await _specs.ListAsync(ct);

        PagedResult<DoctorCardDto> doctors;

        if (result.Success && result.Data is not null)
        {
            doctors = result.Data;
        }
        else
        {
            doctors = new PagedResult<DoctorCardDto>(
                Array.Empty<DoctorCardDto>(),
                0,
                filter.Page,
                filter.PageSize
            );

            ViewData["SearchError"] =
                result.Message ?? "Unable to load doctors. Please try again.";
        }

        var vm = new DoctorListViewModel(
            filter,
            doctors,
            specializations
        );

        return View(vm);
    }

    public IActionResult AccessDenied() => View();

    public IActionResult Error() => View();
}
