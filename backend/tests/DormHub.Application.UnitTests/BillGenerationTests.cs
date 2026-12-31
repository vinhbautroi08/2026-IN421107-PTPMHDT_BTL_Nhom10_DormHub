using DormHub.Application.Features.Contracts.Commands;
using DormHub.Application.Features.Utilities.Commands;
using DormHub.Application.Features.Utilities.Queries;
using DormHub.Domain.Common;
using DormHub.Domain.Enums;
using Microsoft.EntityFrameworkCore;
namespace DormHub.Application.UnitTests;

public class BillGenerationTests
{
    private static async Task<DomainException> FailWith(Func<Task> act) =>
        (await FluentActions.Invoking(act).Should().ThrowAsync<DomainException>()).Which;

    private static DateOnly Today(TestHost host) => VietnamTime.Today(host.Clock.GetUtcNow().UtcDateTime);
    private static string LastMonth(TestHost host) => Today(host).AddMonths(-1).ToString("yyyy-MM");

    /// <summary>100 kWh and 10 m3 at the seeded tariffs cost 195,000 + 60,000 = 255,000 VND.</summary>
    private static RecordMeterReadingCommand Reading(Guid roomId, string month) => new(roomId, month, 0, 100, 0, 10);

    /// <summary>Bills last month for the seeded student's room and returns the bill id.</summary>
    private static async Task<Guid> BillSeededRoomAsync(TestHost host)
    {
        var contract = await host.Db.Contracts.SingleAsync();
        await host.Sender.Send(Reading(contract.RoomId, LastMonth(host)));
        await host.Sender.Send(new GenerateUtilityBillsCommand(LastMonth(host), Today(host).AddDays(10)));
        return (await host.Db.UtilityBills.SingleAsync()).Id;
    }

    [Fact]
    public async Task Generate_AfterAMidMonthTransfer_SplitsEachRoomByDaysStayed()
    {
        var host = await TestHost.CreateAsync();
        // move the clock to the 11th of next month, so the number of days is predictable
        var today = Today(host);
        var monthStart = new DateOnly(today.Year, today.Month, 1).AddMonths(1);
        host.Clock.Advance(TimeSpan.FromDays(monthStart.AddDays(10).DayNumber - today.DayNumber));
        var daysInMonth = DateTime.DaysInMonth(monthStart.Year, monthStart.Month);
        var month = monthStart.ToString("yyyy-MM");

        var contract = await host.Db.Contracts.SingleAsync();
        var roomA101 = contract.RoomId;
        var roomA204 = (await host.Db.Rooms.SingleAsync(r => r.RoomNumber == "204")).Id;
        var roommate = await host.Db.Students.SingleAsync(s => s.StudentCode == "SV0002");
        await host.Sender.Send(new CreateContractCommand(roommate.Id, roomA204, monthStart, monthStart.AddMonths(6), 0));
        await host.Sender.Send(new TransferRoomCommand(contract.Id, roomA204)); // happens on the 11th

        await host.Sender.Send(Reading(roomA101, month));
        await host.Sender.Send(Reading(roomA204, month));
        var created = await host.Sender.Send(new GenerateUtilityBillsCommand(month, monthStart.AddMonths(1).AddDays(10)));

        created.Should().Be(2);
        var bills = await host.Db.UtilityBills.Include(b => b.Shares).ToListAsync();

        var oldRoomShare = bills.Single(b => b.RoomId == roomA101).Shares.Should().ContainSingle().Subject;
        oldRoomShare.StudentId.Should().Be(contract.StudentId);
        oldRoomShare.Days.Should().Be(10); // days 1 to 10
        oldRoomShare.Amount.Should().Be(255_000);

        var newRoom = bills.Single(b => b.RoomId == roomA204);
        newRoom.Shares.Single(s => s.StudentId == roommate.Id).Days.Should().Be(daysInMonth);
        newRoom.Shares.Single(s => s.StudentId == contract.StudentId).Days.Should().Be(daysInMonth - 10);
        newRoom.Shares.Sum(s => s.Amount).Should().Be(255_000);
    }

    [Fact]
    public async Task Generate_Twice_DoesNotCreateASecondBill()
    {
        var host = await TestHost.CreateAsync();
        await BillSeededRoomAsync(host);

        var createdAgain = await host.Sender.Send(new GenerateUtilityBillsCommand(LastMonth(host), Today(host).AddDays(10)));

        createdAgain.Should().Be(0);
        (await host.Db.UtilityBills.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task RecordReading_TakesTheOldIndexFromHistory_NotFromTheClient()
    {
        var host = await TestHost.CreateAsync();
        var roomId = (await host.Db.Contracts.SingleAsync()).RoomId;
        await host.Sender.Send(Reading(roomId, LastMonth(host)));
        var thisMonth = Today(host).ToString("yyyy-MM");

        await host.Sender.Send(new RecordMeterReadingCommand(roomId, thisMonth, 999, 150, 999, 12)); // 999 must be ignored

        var saved = await host.Db.MeterReadings.SingleAsync(m => m.BillingMonth == thisMonth);
        saved.ElectricOld.Should().Be(100);
        saved.WaterOld.Should().Be(10);
    }

    [Fact]
    public async Task RecordReading_ForTheSameMonthAgain_ThrowsDuplicatePeriod()
    {
        var host = await TestHost.CreateAsync();
        var roomId = (await host.Db.Contracts.SingleAsync()).RoomId;
        await host.Sender.Send(Reading(roomId, LastMonth(host)));

        var ex = await FailWith(() => host.Sender.Send(Reading(roomId, LastMonth(host))));

        ex.ErrorCode.Should().Be("DUPLICATE_BILL_PERIOD");
    }

    [Fact]
    public async Task RecordReading_LowerThanThePreviousIndex_ThrowsInvalidReading()
    {
        var host = await TestHost.CreateAsync();
        var roomId = (await host.Db.Contracts.SingleAsync()).RoomId;
        await host.Sender.Send(Reading(roomId, LastMonth(host)));

        var ex = await FailWith(() => host.Sender.Send(
            new RecordMeterReadingCommand(roomId, Today(host).ToString("yyyy-MM"), null, 90, null, 12)));

        ex.ErrorCode.Should().Be("INVALID_METER_READING");
    }

    [Fact]
    public async Task RecordPayment_PartThenRest_MarksTheBillPaid()
    {
        var host = await TestHost.CreateAsync();
        var billId = await BillSeededRoomAsync(host);

        var receipt1 = await host.Sender.Send(new RecordPaymentCommand(billId, 100_000, PaymentMethod.Cash, null));
        (await host.Db.UtilityBills.SingleAsync()).Status.Should().Be(BillStatus.Unpaid);
        var receipt2 = await host.Sender.Send(new RecordPaymentCommand(billId, 155_000, PaymentMethod.BankTransfer, null));

        var bill = await host.Db.UtilityBills.SingleAsync();
        bill.Status.Should().Be(BillStatus.Paid);
        bill.PaidAmount.Should().Be(255_000);
        receipt2.Should().NotBe(receipt1);
    }

    [Fact]
    public async Task Receipt_CanBeDownloadedByItsOwner_ButNotByAnotherStudent()
    {
        var host = await TestHost.CreateAsync();
        var billId = await BillSeededRoomAsync(host);
        var owner = await host.Db.Users.SingleAsync(u => u.Username == "student");
        var other = await host.Db.Users.SingleAsync(u => u.Username == "SV0002");
        host.CurrentUser.Role = RoleType.Student;

        host.CurrentUser.Id = owner.Id;
        var file = await host.Sender.Send(new GetBillReceiptPdfQuery(billId));
        file.Content.Take(4).Should().Equal("%PDF"u8.ToArray());

        host.CurrentUser.Id = other.Id;
        var ex = await FailWith(() => host.Sender.Send(new GetBillReceiptPdfQuery(billId)));
        ex.Status.Should().Be(404); // does not even reveal that the bill exists
    }
}
