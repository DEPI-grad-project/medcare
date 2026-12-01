using MediCare.Data;
using MediCare.Data.Repositories;
using MediCare.Data.Seed;
using MediCare.Services.Registration;
using MediCare.Web.Infrastructure;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

// Data layer. The DbContext is only touched once a real service uses it, so the app runs without a database in v1.
builder.Services.AddDbContext<ApplicationDbContext>(o => o.UseSqlServer(config.GetConnectionString("Default")));
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

// Features: each owner edits only their own AddXxxFeature method (MediCare.Services/Registration).
builder.Services
    .AddFakeStore()
    .AddBookingFeature(config)      // Mohamed
    .AddDoctorsFeature(config)      // Leqaa
    .AddAccountsFeature(config)     // Malak
    .AddAdminFeature(config);       // Natalie

builder.Services.AddControllersWithViews();

// Placeholder authentication until Malak's Identity is merged (feature/identity replaces this block).
builder.Services.AddAuthentication("Cookies").AddCookie("Cookies", o =>
{
    o.LoginPath = "/Dev/Role";
    o.AccessDeniedPath = "/Home/AccessDenied";
});
builder.Services.AddAuthorization();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
if (app.Environment.IsDevelopment()) app.UseMiddleware<DevRoleMiddleware>();   // role switcher, development only
app.UseAuthorization();

app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");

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
