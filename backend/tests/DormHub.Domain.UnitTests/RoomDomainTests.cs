using DormHub.Domain.Common;
using DormHub.Domain.Entities;
using DormHub.Domain.Enums;
using DormHub.Domain.Services;
namespace DormHub.Domain.UnitTests;

public class RoomDomainTests
{
    private static Room NewRoom(int capacity = 1) => Room.Create(Guid.NewGuid(), "101", capacity, GenderType.Male, 100);

    [Fact]
    public void IncrementOccupancy_WhenRoomIsFull_ThrowsRoomCapacityExceededException()
    {
        var room = NewRoom();
        room.IncrementOccupancy(GenderType.Male);
        room.Status.Should().Be(RoomStatus.Full);
        room.Invoking(r => r.IncrementOccupancy(GenderType.Male)).Should().Throw<RoomCapacityExceededException>();
    }

    [Fact]
    public void IncrementOccupancy_WhenGenderDiffers_ThrowsGenderMismatch() =>
        NewRoom().Invoking(r => r.IncrementOccupancy(GenderType.Female)).Should().Throw<DomainException>()
            .Which.ErrorCode.Should().Be("ROOM_GENDER_MISMATCH");

    [Fact]
    public void IncrementOccupancy_WhenUnderMaintenance_Throws()
    {
        var room = NewRoom(4);
        room.SetMaintenance(true);
        room.Invoking(r => r.IncrementOccupancy(GenderType.Male)).Should().Throw<RoomCapacityExceededException>();
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(50, 95000)]
    [InlineData(120, 241000)] // 50*1900 + 50*2000 + 20*2300
    public void Calculate_WithTieredRates_ReturnsProgressiveTotal(int usage, int expected)
    {
        TariffRate[] tiers =
        [
            new() { TierOrder = 1, UpTo = 50, UnitPrice = 1900 }, new() { TierOrder = 2, UpTo = 100, UnitPrice = 2000 },
            new() { TierOrder = 3, UnitPrice = 2300 }
        ];
        new TieredPricingStrategy().Calculate(usage, tiers).Should().Be(expected);
    }

    [Fact]
    public void ValidateReadings_WhenNewIsLower_Throws() =>
        new UtilityMeterReading { BillingMonth = "2026-12", ElectricOld = 10, ElectricNew = 9 }
            .Invoking(r => r.ValidateReadings()).Should().Throw<DomainException>();

    [Fact]
    public void SplitAndPenalty_KeepTotalsConsistent()
    {
        var bill = new UtilityBill { BillingMonth = "2026-11", ElectricAmount = 100_000, DueDate = new(2026, 12, 10) };
        bill.Split([(Guid.NewGuid(), 30), (Guid.NewGuid(), 15)]);
        bill.Shares.Sum(s => s.Amount).Should().Be(100_000);
        bill.ApplyLatePenalty(new(2026, 12, 11));
        bill.Status.Should().Be(BillStatus.Overdue);
        bill.Shares.Sum(s => s.Amount).Should().Be(bill.TotalAmount);
        bill.RecordPayment(bill.TotalAmount, null, PaymentMethod.Cash, DateTime.UtcNow);
        bill.Status.Should().Be(BillStatus.Paid);
    }

    [Fact]
    public void EnsureValid_WhenRevoked_Throws()
    {
        var pass = new GatePassQr { TokenPayload = "p", SignatureHash = "s" };
        pass.SyncExpiry(new(2027, 1, 1));
        pass.Revoke();
        pass.Invoking(p => p.EnsureValid(new DateTime(2026, 12, 1))).Should().Throw<DomainException>()
            .Which.ErrorCode.Should().Be("QR_EXPIRED_OR_REVOKED");
    }

    [Fact]
    public void EnsureNoPassback_Within60Seconds_Throws()
    {
        var now = DateTime.UtcNow;
        FluentActions.Invoking(() => GateAccessLog.EnsureNoPassback(now.AddSeconds(-59), now)).Should().Throw<DomainException>();
        FluentActions.Invoking(() => GateAccessLog.EnsureNoPassback(now.AddSeconds(-60), now)).Should().NotThrow();
    }

    [Theory]
    [InlineData(15, 29, false)] // 22:29 Vietnam
    [InlineData(15, 31, true)]  // 22:31
    public void IsLate_AfterCurfew_IsFlagged(int hourUtc, int minute, bool expected) =>
        GateAccessLog.IsLate(GateDirection.In, new DateTime(2026, 12, 1, hourUtc, minute, 0, DateTimeKind.Utc), new(22, 30))
            .Should().Be(expected);
}
