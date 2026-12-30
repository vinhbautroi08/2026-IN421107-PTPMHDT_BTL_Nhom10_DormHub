using DormHub.Domain.Common;
using DormHub.Domain.Entities;
namespace DormHub.Domain.Services;

public interface IUtilityPricingStrategy
{
    decimal Calculate(int usage, IEnumerable<TariffRate> tiers);
}

public sealed class TieredPricingStrategy : IUtilityPricingStrategy
{
    public decimal Calculate(int usage, IEnumerable<TariffRate> tiers)
    {
        decimal total = 0;
        var floor = 0;
        foreach (var tier in tiers.OrderBy(t => t.TierOrder))
        {
            var ceiling = tier.UpTo ?? int.MaxValue;
            var units = Math.Min(usage, ceiling) - floor;
            if (units <= 0) break;
            total += units * tier.UnitPrice;
            floor = ceiling;
        }
        if (usage > floor) throw new DomainException("TARIFF_NOT_CONFIGURED", "No tariff covers this usage.", 422);
        return total;
    }
}
