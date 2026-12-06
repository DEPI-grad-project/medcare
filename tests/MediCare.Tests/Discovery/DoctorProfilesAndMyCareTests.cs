using System.Security.Claims;
using MediCare.Data.Enums;
using MediCare.Services.Contracts.Accounts;
using MediCare.Services.Contracts.Booking;
using MediCare.Services.Contracts.Common;
using MediCare.Services.Contracts.Dtos;
using MediCare.Services.Infrastructure;
using MediCare.Tests.Helpers;
using MediCare.Web.Controllers;
using MediCare.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;

namespace MediCare.Tests.Discovery;

public class DoctorProfilesAndMyCareTests
{
    private static readonly DateTime Now = new(2026, 12, 2, 10, 0, 0, DateTimeKind.Utc);
    private static readonly IClinicClock Clock = new ClinicClock(new FixedTimeProvider(Now), ClinicClock.FindClinicZone());

    private sealed class StubDiscoveryService : IDoctorDiscoveryService
    {
        private readonly Dictionary<int, DoctorDetailsDto> _doctors = new();
        public Exception? ThrowOnProfile { get; set; }

        public StubDiscoveryService Add(DoctorDetailsDto dto)
        {
            _doctors[dto.Id] = dto;
            return this;
        }

        public Task<ServiceResult<PagedResult<DoctorCardDto>>> SearchAsync(DoctorFilter filter, CancellationToken ct = default) =>
            throw new NotImplementedException();

        public Task<ServiceResult<DoctorDetailsDto>> GetProfileAsync(int doctorId, CancellationToken ct = default)
        {
            if (ThrowOnProfile is not null) throw ThrowOnProfile;
            return Task.FromResult(_doctors.TryGetValue(doctorId, out var d)
                ? ServiceResult<DoctorDetailsDto>.Ok(d)
                : ServiceResult<DoctorDetailsDto>.Fail(ErrorCodes.NotFound));
        }
    }

    private sealed class ThrowingAvailabilityService : IAvailabilityService
    {
        public Task<ServiceResult<IReadOnlyList<SlotDto>>> GetSlotsAsync(int doctorId, DateTime fromUtc, DateTime toUtc, CancellationToken ct = default) =>
            throw new InvalidOperationException("Availability unavailable");

        public Task<IReadOnlyList<SlotDto>> GetSlotsAsync(int doctorId, DateOnly date, CancellationToken ct = default) =>
            throw new InvalidOperationException("Availability unavailable");

        public Task<bool> IsSlotFreeAsync(int doctorId, DateTime startUtc, CancellationToken ct = default) =>
            throw new InvalidOperationException("Availability unavailable");
    }

    private sealed class StubPatientService : IPatientService
    {
        public ServiceResult<PatientProfileDto> Result { get; set; } = ServiceResult<PatientProfileDto>.Fail(ErrorCodes.NotFound);

        public Task<ServiceResult<PatientProfileDto>> GetProfileAsync(int patientId, CancellationToken ct = default) =>
            Task.FromResult(Result);

        public Task<ServiceResult<PatientProfileDto>> GetByUserIdAsync(string userId, CancellationToken ct = default) =>
            Task.FromResult(Result);

        public Task<ServiceResult> UpdateProfileAsync(int patientId, UpdatePatientProfileRequest request, CancellationToken ct = default) =>
            throw new NotImplementedException();

        public Task<ServiceResult> SetAccessAsync(int patientId, bool active, CancellationToken ct = default) =>
            throw new NotImplementedException();

        public Task<PagedResult<PatientProfileDto>> SearchAsync(string? query, bool? active, int page = 1, int pageSize = 20, CancellationToken ct = default) =>
            throw new NotImplementedException();
    }

    private sealed class StubAppointmentService : IAppointmentService
    {
        public IReadOnlyList<AppointmentDto> Items { get; set; } = Array.Empty<AppointmentDto>();
        public Exception? ThrowOnList { get; set; }

        public Task<IReadOnlyList<AppointmentDto>> GetForPatientAsync(int patientId, AppointmentStatus? status = null, CancellationToken ct = default)
        {
            if (ThrowOnList is not null) throw ThrowOnList;
            var list = status is AppointmentStatus st ? Items.Where(a => a.Status == st).ToList() : Items;
            return Task.FromResult<IReadOnlyList<AppointmentDto>>(list);
        }

        public Task<ServiceResult<AppointmentDto>> BookAsync(BookAppointmentRequest request, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<ServiceResult> CancelAsync(int appointmentId, int patientId, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<ServiceResult<AppointmentDto>> RescheduleAsync(RescheduleRequest request, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<ServiceResult> ConfirmAsync(int appointmentId, int doctorId, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<ServiceResult> RejectAsync(int appointmentId, int doctorId, string? reason, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<ServiceResult> CompleteAsync(int appointmentId, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<ServiceResult> AdminCancelAsync(int appointmentId, string? reason, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<ServiceResult<AppointmentDto>> GetByIdAsync(int appointmentId, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<AppointmentDto>> GetForDoctorAsync(int doctorId, DateTime? fromUtc = null, DateTime? toUtc = null, AppointmentStatus? status = null, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<PagedResult<AppointmentDto>> GetAllAsync(AppointmentFilter filter, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<AppointmentDto>> GetUpcomingAsync(TimeSpan window, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<ServiceResult> MarkReminderSentAsync(int appointmentId, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<bool> HasRelationshipAsync(int doctorId, int patientId, CancellationToken ct = default) => throw new NotImplementedException();
    }

    private static DoctorProfilesController CreateDoctorController(IDoctorDiscoveryService discovery, IAvailabilityService availability)
    {
        return new DoctorProfilesController(discovery, availability, Clock, NullLogger<DoctorProfilesController>.Instance)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
    }

    private static MyCareController CreateMyCareController(IPatientService patients, IAppointmentService appointments, int? patientId = 1)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, "pat-user-1"),
            new(ClaimTypes.Role, Roles.Patient)
        };
        if (patientId is int pid) claims.Add(new Claim("patient_id", pid.ToString()));
        var user = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));

        return new MyCareController(patients, appointments, Clock, NullLogger<MyCareController>.Instance)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = user }
            }
        };
    }

    [Fact]
    public async Task Doctor_profile_loads_details_and_filters_out_past_and_taken_slots()
    {
        var doc = new DoctorDetailsDto(1, "Dr. Salma Hassan", "Cardiology", "Mansoura", "Nile Hospital",
            "Experienced cardiologist.", 450m, 30, 12, null,
            new[] { new DayHoursDto(DayOfWeek.Wednesday, TimeSpan.FromHours(9), TimeSpan.FromHours(17), false) });
        var discovery = new StubDiscoveryService().Add(doc);
        var availability = new StubAvailabilityService()
            .Add(1, new DateOnly(2026, 12, 2), new SlotDto(Now.AddHours(-1), Now.AddMinutes(-30), true))
            .Add(1, new DateOnly(2026, 12, 2), new SlotDto(Now.AddHours(2), Now.AddHours(2.5), false))
            .Open(1, new DateOnly(2026, 12, 2), Now.AddHours(3))
            .Open(1, new DateOnly(2026, 12, 3), Now.AddDays(1).AddHours(1));
        var controller = CreateDoctorController(discovery, availability);

        var action = Assert.IsType<ViewResult>(await controller.Profile(1, CancellationToken.None));
        var vm = Assert.IsType<DoctorProfilePageViewModel>(action.Model);

        Assert.Equal(200, controller.Response.StatusCode);
        Assert.Null(vm.ErrorTitle);
        Assert.Equal("Dr. Salma Hassan", vm.Doctor!.Name);
        Assert.Equal(2, vm.AvailableDates.Count);
        Assert.Equal(new DateOnly(2026, 12, 2), vm.AvailableDates[0].Date);
        Assert.Single(vm.AvailableDates[0].OpenSlotsUtc, Now.AddHours(3));
    }

    [Fact]
    public async Task Missing_doctor_profile_returns_404_with_error_state()
    {
        var controller = CreateDoctorController(new StubDiscoveryService(), new StubAvailabilityService());

        var action = Assert.IsType<ViewResult>(await controller.Profile(999, CancellationToken.None));
        var vm = Assert.IsType<DoctorProfilePageViewModel>(action.Model);

        Assert.Equal(StatusCodes.Status404NotFound, controller.Response.StatusCode);
        Assert.NotNull(vm.ErrorTitle);
        Assert.Null(vm.Doctor);
    }

    [Fact]
    public async Task Availability_failure_still_renders_doctor_profile_with_availability_error()
    {
        var doc = new DoctorDetailsDto(1, "Dr. Salma Hassan", "Cardiology", "Mansoura", null, null, 450m, 30, 10, null, Array.Empty<DayHoursDto>());
        var controller = CreateDoctorController(new StubDiscoveryService().Add(doc), new ThrowingAvailabilityService());

        var action = Assert.IsType<ViewResult>(await controller.Profile(1, CancellationToken.None));
        var vm = Assert.IsType<DoctorProfilePageViewModel>(action.Model);

        Assert.NotNull(vm.Doctor);
        Assert.NotNull(vm.AvailabilityError);
        Assert.Empty(vm.AvailableDates);
    }

    [Fact]
    public void MyCare_requires_Patient_role()
    {
        var attr = Assert.Single(typeof(MyCareController).GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true).Cast<AuthorizeAttribute>());
        Assert.Equal(Roles.Patient, attr.Roles);
    }

    [Fact]
    public async Task MyCare_splits_upcoming_and_past_appointments_and_computes_kpis()
    {
        var patients = new StubPatientService
        {
            Result = ServiceResult<PatientProfileDto>.Ok(
                new PatientProfileDto(1, "pat-user-1", "Ahmed Mansour", "ahmed@example.com", "+201000000001", null, "A+", null, null, true))
        };
        var appointments = new StubAppointmentService
        {
            Items = new[]
            {
                new AppointmentDto(1, "MC-10001", 1, "Dr. Salma Hassan", "Cardiology", 1, "Ahmed Mansour", Now.AddDays(2), Now.AddDays(2).AddMinutes(30), AppointmentStatus.Confirmed, AppointmentType.Consultation, "Checkup", 450m),
                new AppointmentDto(2, "MC-10002", 2, "Dr. Nour El-Din", "Pediatrics", 1, "Ahmed Mansour", Now.AddDays(1), Now.AddDays(1).AddMinutes(30), AppointmentStatus.Pending, AppointmentType.FollowUp, "Follow-up", 300m),
                new AppointmentDto(3, "MC-10003", 3, "Dr. Hana Mostafa", "Dermatology", 1, "Ahmed Mansour", Now.AddDays(-5), Now.AddDays(-5).AddMinutes(30), AppointmentStatus.Completed, AppointmentType.Consultation, "Rash", 320m),
                new AppointmentDto(4, "MC-10004", 4, "Dr. Youssef Adel", "Cardiology", 1, "Ahmed Mansour", Now.AddDays(3), Now.AddDays(3).AddMinutes(30), AppointmentStatus.Cancelled, AppointmentType.Consultation, null, 550m)
            }
        };
        var controller = CreateMyCareController(patients, appointments);

        var action = Assert.IsType<ViewResult>(await controller.Index(null, null, CancellationToken.None));
        var vm = Assert.IsType<MyCareIndexViewModel>(action.Model);

        Assert.Null(vm.Error);
        Assert.Equal(2, vm.UpcomingCount);
        Assert.Equal(2, vm.PastCount);
        Assert.Equal(1, vm.PendingCount);
        Assert.Equal(1, vm.CompletedCount);
        Assert.Equal(new[] { "MC-10002", "MC-10001" }, vm.Upcoming.Select(a => a.BookingReference).ToArray());
        Assert.Equal(new[] { "MC-10004", "MC-10003" }, vm.Past.Select(a => a.BookingReference).ToArray());
    }

    [Fact]
    public async Task MyCare_shows_error_state_when_appointments_service_fails()
    {
        var patients = new StubPatientService
        {
            Result = ServiceResult<PatientProfileDto>.Ok(
                new PatientProfileDto(1, "pat-user-1", "Ahmed Mansour", "ahmed@example.com", null, null, null, null, null, true))
        };
        var appointments = new StubAppointmentService { ThrowOnList = new InvalidOperationException("DB down") };
        var controller = CreateMyCareController(patients, appointments);

        var action = Assert.IsType<ViewResult>(await controller.Index(null, null, CancellationToken.None));
        var vm = Assert.IsType<MyCareIndexViewModel>(action.Model);

        Assert.NotNull(vm.Error);
        Assert.Empty(vm.Upcoming);
        Assert.Empty(vm.Past);
    }
}
