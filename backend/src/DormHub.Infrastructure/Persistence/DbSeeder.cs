using DormHub.Application.Common.Interfaces;
using DormHub.Domain.Common;
using DormHub.Domain.Entities;
using DormHub.Domain.Enums;
using Microsoft.EntityFrameworkCore;
namespace DormHub.Infrastructure.Persistence;

public static class DbSeeder
{
    public const string DemoPassword = "Dorm@123";

    public static async Task SeedAsync(DormHubDbContext db, IPasswordHasher hasher, DateTime now)
    {
        if (await db.Users.AnyAsync()) return;
        var hash = hasher.Hash(DemoPassword);
        User NewUser(string name, string full, RoleType role)
        {
            var u = new User { Username = name, FullName = full, Role = role, PasswordHash = hash };
            db.Users.Add(u);
            return u;
        }
        NewUser("admin", "Ban Quản lý KTX", RoleType.Admin);
        NewUser("manager", "Cán bộ KTX", RoleType.Manager);
        NewUser("guard", "Bảo vệ cổng", RoleType.Guard);

        Student NewStudent(string username, string code, string full, GenderType gender)
        {
            var s = new Student
            {
                UserId = NewUser(username, full, RoleType.Student).Id, StudentCode = code, FullName = full, Gender = gender,
                Faculty = "Công nghệ và Kỹ thuật", Phone = "0900000000", CitizenId = "087000000000"
            };
            db.Students.Add(s);
            return s;
        }
        var an = NewStudent("student", "SV0001", "Nguyễn Văn An", GenderType.Male);
        NewStudent("SV0002", "SV0002", "Trần Văn Bình", GenderType.Male);
        NewStudent("SV0003", "SV0003", "Lê Thị Chi", GenderType.Female);

        var a = new Building { Code = "A", Name = "Tòa A (Nam)", GenderPolicy = GenderType.Male };
        var b = new Building { Code = "B", Name = "Tòa B (Nữ)", GenderPolicy = GenderType.Female };
        db.Buildings.AddRange(a, b);
        var full = Room.Create(a.Id, "101", 1, GenderType.Male, 400_000); // one bed: demo BR-01
        db.Rooms.AddRange(full,
            Room.Create(a.Id, "204", 4, GenderType.Male, 300_000),
            Room.Create(b.Id, "101", 4, GenderType.Female, 300_000));

        var today = VietnamTime.Today(now);
        var first = new DateOnly(today.Year, today.Month, 1).AddMonths(-1);
        db.Contracts.Add(Contract.Create("HD-SV0001-DEMO", an, full, first, today.AddMonths(5), 500_000));

        void Tariff(UtilityType type, params (int? UpTo, decimal Price)[] tiers) =>
            db.TariffRates.AddRange(tiers.Select((t, i) => new TariffRate
            { Type = type, EffectiveFrom = new DateOnly(2026, 1, 1), TierOrder = i + 1, UpTo = t.UpTo, UnitPrice = t.Price }));
        Tariff(UtilityType.Electric, (50, 1900), (100, 2000), (200, 2300), (null, 2900));
        Tariff(UtilityType.Water, (10, 6000), (20, 7500), (null, 9000));

        await db.SaveChangesAsync();
    }
}
