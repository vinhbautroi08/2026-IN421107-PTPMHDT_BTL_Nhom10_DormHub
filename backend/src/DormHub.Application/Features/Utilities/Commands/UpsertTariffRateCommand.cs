namespace DormHub.Application.Features.Utilities.Commands;

public record TierInput(int? UpTo, decimal UnitPrice);
/// <summary>Replaces the whole tier table of one utility for one effective date.</summary>
public record UpsertTariffRateCommand(UtilityType Type, DateOnly EffectiveFrom, List<TierInput> Tiers) : ICommand<bool>;

public class UpsertTariffRateCommandValidator : AbstractValidator<UpsertTariffRateCommand>
{
    public UpsertTariffRateCommandValidator()
    {
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.Tiers).NotEmpty().Must(t =>
        {
            if (t is null || t.Count == 0 || t[^1].UpTo is not null) return false;
            var bounds = t.SkipLast(1).Select(x => x.UpTo).ToList();
            return bounds.All(b => b > 0) && bounds.Zip(bounds.Skip(1)).All(p => p.First < p.Second);
        }).WithMessage("Tier limits must increase and the last tier must be unlimited.");
        RuleForEach(x => x.Tiers).Must(t => t.UnitPrice >= 0);
    }
}

public class UpsertTariffRateCommandHandler(IApplicationDbContext db) : IRequestHandler<UpsertTariffRateCommand, bool>
{
    public async Task<bool> Handle(UpsertTariffRateCommand r, CancellationToken ct)
    {
        db.TariffRates.RemoveRange(await db.TariffRates.Where(t => t.Type == r.Type && t.EffectiveFrom == r.EffectiveFrom).ToListAsync(ct));
        db.TariffRates.AddRange(r.Tiers.Select((t, i) => new TariffRate
        { Type = r.Type, EffectiveFrom = r.EffectiveFrom, TierOrder = i + 1, UpTo = t.UpTo, UnitPrice = t.UnitPrice }));
        await db.SaveChangesAsync(ct);
        return true;
    }
}
