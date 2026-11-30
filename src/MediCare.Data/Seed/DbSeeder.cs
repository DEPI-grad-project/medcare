using MediCare.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Seed;

// Reference data only. Demo doctors/patients come from the Fakes until the real services are ready.
public static class DbSeeder
{
    public static async Task SeedAsync(ApplicationDbContext db, CancellationToken ct = default)
    {
        if (!await db.Specializations.AnyAsync(ct))
        {
            db.Specializations.AddRange(
                new Specialization { Name = "Cardiology" },
                new Specialization { Name = "Dermatology" },
                new Specialization { Name = "Pediatrics" },
                new Specialization { Name = "Orthopedics" });
        }
        if (!await db.ClinicSettings.AnyAsync(ct)) db.ClinicSettings.Add(new ClinicSettings());
        await db.SaveChangesAsync(ct);
    }
}
