using MediCare.Services.Contracts.Common;
using MediCare.Services.Time;
using Microsoft.Extensions.DependencyInjection;

namespace MediCare.Services.Registration;

// Owner: Natalie. One clock for the whole app (no Fake: it only reads the system time).
public static class ClinicClockRegistration
{
    public static IServiceCollection AddClinicClock(this IServiceCollection s) =>
        s.AddSingleton<IClinicClock>(_ => new ClinicClock());
}
