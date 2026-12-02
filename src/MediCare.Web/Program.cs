using MediCare.Data;
using MediCare.Data.Repositories;
using MediCare.Data.Seed;
using MediCare.Services.Contracts.Accounts;
using MediCare.Services.Registration;
using MediCare.Web.Hubs;
using MediCare.Web.Infrastructure;
using MediCare.Web.Realtime;
using Microsoft.EntityFrameworkCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

// Logging: Serilog, configured from the "Serilog" section of appsettings (console + daily rolling file under logs/).
builder.Host.UseSerilog((ctx, services, lc) => lc
    .ReadFrom.Configuration(ctx.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

// Data layer. The DbContext is only touched once a real service uses it, so the app runs without a database in v1.
builder.Services.AddDbContext<ApplicationDbContext>(o => o.UseSqlServer(config.GetConnectionString("Default")));
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

// Features: each owner edits only their own AddXxxFeature method (MediCare.Services/Registration).
builder.Services
    .AddFakeStore()
    .AddSharedServices()            // Mohamed (IClinicClock)
    .AddBookingFeature(config)      // Mohamed
    .AddDoctorsFeature(config)      // Leqaa
    .AddAccountsFeature(config)     // Malak
    .AddAdminFeature(config)        // Natalie
    .AddAdminManagement();          // Ashraf: admin doctors/patients/appointments screens

builder.Services.AddControllersWithViews();

// Real-time notifications. The SignalR notifier replaces the log-only one registered by AddAccountsFeature.
builder.Services.AddSignalR();
builder.Services.AddScoped<IRealtimeNotifier, SignalRRealtimeNotifier>();
builder.Services.AddHealthChecks();

// Placeholder authentication until Malak's Identity is merged (feature/identity replaces this block).
builder.Services.AddAuthentication("Cookies").AddCookie("Cookies", o =>
{
    o.LoginPath = "/Account/Login";
    o.AccessDeniedPath = "/Home/AccessDenied";
});
builder.Services.AddAuthorization();

// Errors: one handler logs with the trace id, then /Error renders the friendly page.
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

var app = builder.Build();

// Development keeps the detailed exception page unless Errors:FriendlyInDevelopment is true (to test the Error page).
if (!app.Environment.IsDevelopment() || config.GetValue<bool>("Errors:FriendlyInDevelopment"))
    app.UseExceptionHandler("/Error");
if (!app.Environment.IsDevelopment()) app.UseHsts();
app.UseStatusCodePagesWithReExecute("/Error/{0}");   // 404, 403 and other empty error responses

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseSerilogRequestLogging();   // one line per request: method, path, status, elapsed
app.UseRouting();
app.UseAuthentication();
if (app.Environment.IsDevelopment()) app.UseMiddleware<DevRoleMiddleware>();   // role switcher, development only
app.UseAuthorization();

app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapHub<NotificationHub>("/hubs/notifications");
app.MapHealthChecks("/health");   // Healthy / Unhealthy only, no details

// Optional: create/migrate the database and seed reference data (Database:MigrateOnStart = true).
// Database:SeedDemoData = true also seeds the demo users, doctors, patients and 12 months of appointments (dev only).
if (config.GetValue<bool>("Database:MigrateOnStart"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await db.Database.MigrateAsync();
    await DbSeeder.SeedAsync(db, config.GetValue<bool>("Database:SeedDemoData"));
}

app.Run();
