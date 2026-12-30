using DormHub.Domain.Services;
namespace DormHub.Application.Features.Utilities.Commands;

public record GenerateUtilityBillsCommand(string BillingMonth, DateOnly DueDate) : ICommand<int>, IAuditableCommand
{
    Guid? IAuditableCommand.EntityId => null;
}

public class GenerateUtilityBillsCommandValidator : AbstractValidator<GenerateUtilityBillsCommand>
{
    public GenerateUtilityBillsCommandValidator()
    {
        RuleFor(x => x.BillingMonth).Matches(@"^\d{4}-(0[1-9]|1[0-2])$");
        RuleFor(x => x.DueDate).NotEmpty();
    }
}

public class GenerateUtilityBillsCommandHandler(IApplicationDbContext db, IUtilityPricingStrategy pricing)
    : IRequestHandler<GenerateUtilityBillsCommand, int>
{
    public async Task<int> Handle(GenerateUtilityBillsCommand r, CancellationToken ct)
    {
        var first = DateOnly.ParseExact(r.BillingMonth + "-01", "yyyy-MM-dd");
        var last = first.AddMonths(1).AddDays(-1);
        var readings = await db.MeterReadings
            .Where(m => m.BillingMonth == r.BillingMonth && !db.UtilityBills.Any(b => b.ReadingId == m.Id)).ToListAsync(ct);
        var rates = await db.TariffRates.Where(t => t.EffectiveFrom <= last).ToListAsync(ct);
        List<TariffRate> Current(UtilityType type) => rates.Where(t => t.Type == type)
            .GroupBy(t => t.EffectiveFrom).OrderByDescending(g => g.Key).FirstOrDefault()?.ToList() ?? [];
        var electric = Current(UtilityType.Electric);
        var water = Current(UtilityType.Water);

        var created = 0;
        foreach (var reading in readings)
        {
            var stays = await db.RoomStays
                .Where(s => s.RoomId == reading.RoomId && s.FromDate <= last && s.ToDate >= first && s.ToDate >= s.FromDate)
                .ToListAsync(ct);
            var days = stays.GroupBy(s => s.StudentId).Select(g => (g.Key, g.Sum(s =>
                (s.ToDate < last ? s.ToDate : last).DayNumber - (s.FromDate > first ? s.FromDate : first).DayNumber + 1))).ToList();
            if (days.Count == 0) continue; // empty room: nothing to charge

            var bill = new UtilityBill
            {
                RoomId = reading.RoomId, ReadingId = reading.Id, BillingMonth = r.BillingMonth, DueDate = r.DueDate,
                ElectricAmount = pricing.Calculate(reading.ElectricNew - reading.ElectricOld, electric),
                WaterAmount = pricing.Calculate(reading.WaterNew - reading.WaterOld, water)
            };
            bill.Split(days);
            db.UtilityBills.Add(bill);
            created++;
        }
        await db.SaveChangesAsync(ct);
        return created;
    }
}
