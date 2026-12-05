using MediCare.Services.Contracts.Common;
using MediCare.Services.Contracts.Dtos;

namespace MediCare.Services.Contracts.Booking;

// Added in the devlop-test merge: Natalie's discovery and profile pages ask for one clinic (Cairo) day of slots,
// while Mohamed's IAvailabilityService is range based (UTC from/to). This turns a clinic day into that range.
public static class AvailabilityExtensions
{
    public static async Task<IReadOnlyList<SlotDto>> GetSlotsForClinicDayAsync(this IAvailabilityService availability,
        IClinicClock clock, int doctorId, DateOnly clinicDate, CancellationToken ct = default)
    {
        var fromUtc = clock.ToUtc(clinicDate, TimeSpan.Zero);
        var toUtc = clock.ToUtc(clinicDate.AddDays(1), TimeSpan.Zero);
        var result = await availability.GetSlotsAsync(doctorId, fromUtc, toUtc, ct);
        return result.Success && result.Data is not null ? result.Data : Array.Empty<SlotDto>();
    }
}
