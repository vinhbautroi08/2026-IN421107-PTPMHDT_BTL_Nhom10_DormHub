using DormHub.Domain.Common;
using DormHub.Domain.Entities;
using DormHub.Domain.Services;
namespace DormHub.Domain.UnitTests;

public class TieredPricingStrategyTests
{
    private readonly TieredPricingStrategy _strategy = new();

    private static TariffRate Tier(int order, int? upTo, decimal price) => new() { TierOrder = order, UpTo = upTo, UnitPrice = price };
    private static TariffRate[] Electric() => [Tier(1, 50, 1900), Tier(2, 100, 2000), Tier(3, 200, 2300), Tier(4, null, 2900)];
    private static TariffRate[] Water() => [Tier(1, 10, 6000), Tier(2, 20, 7500), Tier(3, null, 9000)];

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1_900)]
    [InlineData(50, 95_000)]      // exactly the first limit
    [InlineData(51, 97_000)]      // one unit into tier 2
    [InlineData(100, 195_000)]
    [InlineData(101, 197_300)]
    [InlineData(200, 425_000)]
    [InlineData(201, 427_900)]    // one unit into the unlimited tier
    [InlineData(1000, 2_745_000)]
    public void Calculate_Electricity_IsProgressive(int usage, int expected) =>
        _strategy.Calculate(usage, Electric()).Should().Be(expected);

    [Theory]
    [InlineData(10, 60_000)]
    [InlineData(15, 97_500)]
    [InlineData(25, 180_000)]
    public void Calculate_Water_IsProgressive(int usage, int expected) =>
        _strategy.Calculate(usage, Water()).Should().Be(expected);

    [Fact]
    public void Calculate_DoesNotDependOnTheOrderOfTheTierList() =>
        _strategy.Calculate(120, Electric().Reverse()).Should().Be(241_000);

    [Fact]
    public void Calculate_WithOneUnlimitedTier_IsAFlatPrice() =>
        _strategy.Calculate(37, [Tier(1, null, 1000)]).Should().Be(37_000);

    [Fact]
    public void Calculate_WithoutAnyTariff_ThrowsNotConfigured()
    {
        var ex = _strategy.Invoking(s => s.Calculate(10, [])).Should().Throw<DomainException>().Which;
        ex.ErrorCode.Should().Be("TARIFF_NOT_CONFIGURED");
        ex.Status.Should().Be(422);
    }

    [Fact]
    public void Calculate_WhenUsageExceedsTheLastLimitedTier_ThrowsNotConfigured() =>
        _strategy.Invoking(s => s.Calculate(60, [Tier(1, 50, 1900)])).Should().Throw<DomainException>()
            .Which.ErrorCode.Should().Be("TARIFF_NOT_CONFIGURED");
}
