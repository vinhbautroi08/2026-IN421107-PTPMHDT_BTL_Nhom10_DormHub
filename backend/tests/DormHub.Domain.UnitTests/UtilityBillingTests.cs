using DormHub.Domain.Common;
using DormHub.Domain.Entities;
using DormHub.Domain.Enums;
namespace DormHub.Domain.UnitTests;

/// <summary>Splitting, late penalty, payments and meter readings (BR-05).</summary>
public class UtilityBillingTests
{
    private static readonly Guid First = Guid.NewGuid();
    private static readonly Guid Second = Guid.NewGuid();
    private static readonly DateOnly Due = new(2026, 12, 10);
    private static readonly DateTime Now = new(2026, 12, 5, 3, 0, 0, DateTimeKind.Utc);

    /// <summary>100,000 VND split over 30 and 15 days: 66,666 and 33,334.</summary>
    private static UtilityBill NewBill()
    {
        var bill = new UtilityBill { BillingMonth = "2026-11", ElectricAmount = 60_000, WaterAmount = 40_000, DueDate = Due };
        bill.Split([(First, 30), (Second, 15)]);
        return bill;
    }

    private static StudentBillShare ShareOf(UtilityBill bill, Guid student) => bill.Shares.Single(s => s.StudentId == student);

    [Fact]
    public void Split_IsProportionalToDays_AndTheSharesAddUpToTheTotal()
    {
        var bill = NewBill();
        ShareOf(bill, First).Amount.Should().Be(66_666);
        ShareOf(bill, Second).Amount.Should().Be(33_334); // the last share absorbs the rounding
        bill.Shares.Sum(s => s.Amount).Should().Be(bill.TotalAmount).And.Be(100_000);
    }

    [Fact]
    public void Split_WithNobodyInTheRoom_Throws()
    {
        var bill = new UtilityBill { BillingMonth = "2026-11", ElectricAmount = 1, DueDate = Due };
        bill.Invoking(b => b.Split([])).Should().Throw<DomainException>().Which.ErrorCode.Should().Be("NO_OCCUPANT");
    }

    [Fact]
    public void Split_OfAZeroBill_IsAlreadyPaid()
    {
        var bill = new UtilityBill { BillingMonth = "2026-11", DueDate = Due };
        bill.Split([(First, 30)]);
        bill.Status.Should().Be(BillStatus.Paid);
    }

    [Fact]
    public void ApplyLatePenalty_OnTheDueDate_DoesNothing()
    {
        var bill = NewBill();
        bill.ApplyLatePenalty(Due);
        bill.Status.Should().Be(BillStatus.Unpaid);
        bill.PenaltyAmount.Should().Be(0);
    }

    [Fact]
    public void ApplyLatePenalty_AfterTheDueDate_IsAppliedOnlyOnce()
    {
        var bill = NewBill();
        bill.ApplyLatePenalty(Due.AddDays(1));
        bill.ApplyLatePenalty(Due.AddDays(2));

        bill.Status.Should().Be(BillStatus.Overdue);
        bill.PenaltyAmount.Should().Be(5_000);
        bill.TotalAmount.Should().Be(105_000);
        bill.Shares.Sum(s => s.Amount).Should().Be(bill.TotalAmount);
    }

    [Fact]
    public void ApplyLatePenalty_ChargesOnlyWhatIsStillOwed()
    {
        var bill = NewBill();
        bill.RecordPayment(66_666, First, PaymentMethod.Cash, Now); // first student paid in time

        bill.ApplyLatePenalty(Due.AddDays(1), 0.10m);

        ShareOf(bill, First).Outstanding.Should().Be(0);
        ShareOf(bill, Second).Amount.Should().Be(33_334 + 3_333);
        bill.PenaltyAmount.Should().Be(3_333);
    }

    [Fact]
    public void RecordPayment_PartThenRest_EndsAsPaid()
    {
        var bill = NewBill();

        var first = bill.RecordPayment(40_000, null, PaymentMethod.Cash, Now);
        bill.Status.Should().Be(BillStatus.Unpaid);
        bill.PaidAmount.Should().Be(40_000);

        var second = bill.RecordPayment(60_000, null, PaymentMethod.BankTransfer, Now);
        bill.Status.Should().Be(BillStatus.Paid);
        bill.Payments.Should().HaveCount(2);
        first.ReceiptNo.Should().NotBe(second.ReceiptNo);
    }

    [Fact]
    public void RecordPayment_ForOneStudent_OnlyReducesThatShare()
    {
        var bill = NewBill();
        bill.RecordPayment(10_000, Second, PaymentMethod.Cash, Now);
        ShareOf(bill, Second).PaidAmount.Should().Be(10_000);
        ShareOf(bill, First).PaidAmount.Should().Be(0);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(33_335)] // more than the second student's share, although less than the room total
    public void RecordPayment_WithInvalidAmount_Throws(int amount) =>
        NewBill().Invoking(b => b.RecordPayment(amount, Second, PaymentMethod.Cash, Now)).Should().Throw<DomainException>()
            .Which.ErrorCode.Should().Be("INVALID_PAYMENT_AMOUNT");

    [Theory]
    [InlineData(10, 9, 0, 0)]   // electricity goes backwards
    [InlineData(0, 0, 10, 9)]   // water goes backwards
    [InlineData(-1, 5, 0, 0)]   // negative old index
    public void ValidateReadings_WithBadIndexes_Throws(int electricOld, int electricNew, int waterOld, int waterNew)
    {
        var reading = new UtilityMeterReading
        { BillingMonth = "2026-11", ElectricOld = electricOld, ElectricNew = electricNew, WaterOld = waterOld, WaterNew = waterNew };
        reading.Invoking(r => r.ValidateReadings()).Should().Throw<DomainException>().Which.ErrorCode.Should().Be("INVALID_METER_READING");
    }

    [Fact]
    public void ValidateReadings_WithNoConsumption_IsAllowed() =>
        new UtilityMeterReading { BillingMonth = "2026-11", ElectricOld = 5, ElectricNew = 5, WaterOld = 2, WaterNew = 2 }
            .Invoking(r => r.ValidateReadings()).Should().NotThrow();
}
