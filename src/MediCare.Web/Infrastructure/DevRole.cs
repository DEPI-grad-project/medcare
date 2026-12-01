using System.Security.Claims;
using MediCare.Services.Contracts.Common;

namespace MediCare.Web.Infrastructure;

// Development-only role switcher so nobody waits for the real login. Removed/disabled when Identity is merged.
public static class DevRole
{
    public const string CookieName = "dev_role";

    // Same user ids as DemoData, so the seeded database has these users (Notification FK). Admin is seeded as dev-admin.
    public static readonly Dictionary<string, (string UserId, string Name, int? PatientId, int? DoctorId)> Users = new()
    {
        [Roles.Patient] = ("pat-user-1", "Ahmed Mansour", 1, null),
        [Roles.Doctor] = ("doc-user-1", "Dr. Salma Hassan", null, 1),
        [Roles.Admin] = ("dev-admin", "Admin", null, null)
    };
}

public class DevRoleMiddleware
{
    private readonly RequestDelegate _next;
    public DevRoleMiddleware(RequestDelegate next) => _next = next;

    public Task InvokeAsync(HttpContext ctx)
    {
        if (ctx.Request.Cookies.TryGetValue(DevRole.CookieName, out var role) && role is not null && DevRole.Users.TryGetValue(role, out var u))
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, u.UserId),
                new(ClaimTypes.Name, u.Name),
                new(ClaimTypes.Role, role)
            };
            if (u.PatientId is int pid) claims.Add(new Claim("patient_id", pid.ToString()));
            if (u.DoctorId is int did) claims.Add(new Claim("doctor_id", did.ToString()));
            ctx.User = new ClaimsPrincipal(new ClaimsIdentity(claims, "DevRole"));
        }
        return _next(ctx);
    }
}
