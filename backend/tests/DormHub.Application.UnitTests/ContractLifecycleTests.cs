using DormHub.Application.Features.Contracts.Commands;
using DormHub.Application.Features.Utilities.Commands;
using DormHub.Domain.Common;
using DormHub.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
namespace DormHub.Application.UnitTests;

/// <summary>Renew, terminate (BR-06) and create (BR-04) flows, run through the real MediatR pipeline.</summary>
public class ContractLifecycleTests
{
    private static async Task<DomainException> FailWith(Func<Task> act) =>
        (await FluentActions.Invoking(act).Should().ThrowAsync<DomainException>()).Which;

    private static DateOnly Today(TestHost host) => VietnamTime.Today(host.Clock.GetUtcNow().UtcDateTime);

    private static CreateContractCommand NewContract(TestHost host, Guid studentId, Guid roomId) =>
        new(studentId, roomId, Today(host), Today(host).AddMonths(6), 500_000);

    /// <summary>
    /// Gives the seeded student an unpaid bill: the seeded contract started on the 1st of last month,
    /// so last month's bill covers the whole month for the student (100 kWh and 10 m3 = 255,000 VND).
    /// </summary>
    private static async Task GiveSeededStudentAnUnpaidBillAsync(TestHost host, Guid roomId)
    {
        var month = Today(host).AddMonths(-1).ToString("yyyy-MM");
        await host.Sender.Send(new RecordMeterReadingCommand(roomId, month, 0, 100, 0, 10));
        var created = await host.Sender.Send(new GenerateUtilityBillsCommand(month, Today(host).AddDays(10)));
        created.Should().Be(1);
    }

    // ---------- Renew ----------

    [Fact]
    public async Task Renew_WithLaterDate_UpdatesEndDateAndTheQrExpiry()
    {
        var host = await TestHost.CreateAsync();
        var contract = await host.Db.Contracts.SingleAsync();
        var newEnd = contract.EndDate.AddMonths(1);

        await host.Sender.Send(new RenewContractCommand(contract.Id, newEnd));

        (await host.Db.Contracts.SingleAsync()).EndDate.Should().Be(newEnd);
        var pass = await host.Db.GatePassQrs.SingleAsync(p => !p.IsRevoked);
        pass.ExpiresAt.Should().Be(VietnamTime.EndOfDayUtc(newEnd)); // end of that day, Vietnam time
        (await host.Db.AuditLogs.SingleAsync()).Action.Should().Be(nameof(RenewContractCommand));
    }

    [Fact]
    public async Task Renew_WithDateNotAfterCurrentEnd_ThrowsInvalidPeriod()
    {
        var host = await TestHost.CreateAsync();
        var contract = await host.Db.Contracts.SingleAsync();

        var ex = await FailWith(() => host.Sender.Send(new RenewContractCommand(contract.Id, contract.EndDate)));

        ex.ErrorCode.Should().Be("INVALID_CONTRACT_PERIOD");
        (await host.Db.AuditLogs.CountAsync()).Should().Be(0); // a failed command leaves no audit row
    }

    // ---------- Terminate (BR-06) ----------

    [Fact]
    public async Task Terminate_WhenStudentHasUnpaidBill_ThrowsAndKeepsContractActive()
    {
        var host = await TestHost.CreateAsync();
        var contract = await host.Db.Contracts.SingleAsync();
        await GiveSeededStudentAnUnpaidBillAsync(host, contract.RoomId);

        var ex = await FailWith(() => host.Sender.Send(new TerminateContractCommand(contract.Id, "Moved out", false)));

        ex.ErrorCode.Should().Be("UNPAID_BILLS_EXIST");
        ex.Status.Should().Be(409);
        (await host.Db.Contracts.SingleAsync()).Status.Should().Be(ContractStatus.Active);
    }

    [Fact]
    public async Task Terminate_ByAdminWithForce_SucceedsRevokesQrAndWritesAuditLog()
    {
        var host = await TestHost.CreateAsync(RoleType.Admin);
        var contract = await host.Db.Contracts.SingleAsync();
        await GiveSeededStudentAnUnpaidBillAsync(host, contract.RoomId);

        await host.Sender.Send(new TerminateContractCommand(contract.Id, "Rule violation", true));

        var saved = await host.Db.Contracts.SingleAsync();
        saved.Status.Should().Be(ContractStatus.Terminated);
        saved.TerminationReason.Should().Be("Rule violation");
        (await host.Db.GatePassQrs.SingleAsync()).IsRevoked.Should().BeTrue();
        var room = await host.Db.Rooms.SingleAsync(r => r.Id == contract.RoomId);
        room.CurrentOccupancy.Should().Be(0);
        room.Status.Should().Be(RoomStatus.Available);

        var audit = await host.Db.AuditLogs.SingleAsync(a => a.Action == nameof(TerminateContractCommand));
        audit.Data.Should().Contain("\"Force\":true").And.Contain("Rule violation");
    }

    [Fact]
    public async Task Terminate_ByManagerWithForce_ThrowsForbidden()
    {
        var host = await TestHost.CreateAsync(RoleType.Manager);
        var contract = await host.Db.Contracts.SingleAsync();

        var ex = await FailWith(() => host.Sender.Send(new TerminateContractCommand(contract.Id, "Anything", true)));

        ex.ErrorCode.Should().Be("FORCE_REQUIRES_ADMIN");
        ex.Status.Should().Be(403);
        (await host.Db.Contracts.SingleAsync()).Status.Should().Be(ContractStatus.Active);
    }

    [Fact]
    public async Task Terminate_ByManagerWhenNoDebt_Succeeds()
    {
        var host = await TestHost.CreateAsync(RoleType.Manager);
        var contract = await host.Db.Contracts.SingleAsync();

        await host.Sender.Send(new TerminateContractCommand(contract.Id, "Graduated", false));

        (await host.Db.Contracts.SingleAsync()).Status.Should().Be(ContractStatus.Terminated);
    }

    // ---------- Create (BR-04) ----------

    [Fact]
    public async Task Create_WhenGenderDiffersFromRoom_ThrowsAndLeavesRoomEmpty()
    {
        var host = await TestHost.CreateAsync();
        var female = await host.Db.Students.SingleAsync(s => s.StudentCode == "SV0003");
        var maleRoom = await host.Db.Rooms.SingleAsync(r => r.RoomNumber == "204");

        var ex = await FailWith(() => host.Sender.Send(NewContract(host, female.Id, maleRoom.Id)));

        ex.ErrorCode.Should().Be("ROOM_GENDER_MISMATCH");
        ex.Status.Should().Be(422);
        (await host.Db.Rooms.SingleAsync(r => r.Id == maleRoom.Id)).CurrentOccupancy.Should().Be(0);
        (await host.Db.Contracts.CountAsync()).Should().Be(1); // only the seeded one
    }

    [Fact]
    public async Task Create_ForMatchingRoom_IssuesAQrAndIncreasesOccupancy()
    {
        var host = await TestHost.CreateAsync();
        var student = await host.Db.Students.SingleAsync(s => s.StudentCode == "SV0002");
        var room = await host.Db.Rooms.SingleAsync(r => r.RoomNumber == "204");

        var id = await host.Sender.Send(NewContract(host, student.Id, room.Id));

        (await host.Db.Rooms.SingleAsync(r => r.Id == room.Id)).CurrentOccupancy.Should().Be(1);
        var pass = await host.Db.GatePassQrs.SingleAsync(p => p.ContractId == id);
        pass.IsRevoked.Should().BeFalse();
        pass.ExpiresAt.Should().Be(VietnamTime.EndOfDayUtc(Today(host).AddMonths(6)));
    }

    [Theory]
    [InlineData(0, 30, true)]    // valid
    [InlineData(10, 10, false)]  // ends the day it starts
    [InlineData(-60, -30, false)] // already over
    public void CreateValidator_ChecksTheContractPeriod(int startOffsetDays, int endOffsetDays, bool valid)
    {
        var clock = new FakeClock(DateTimeOffset.UtcNow);
        var today = VietnamTime.Today(clock.GetUtcNow().UtcDateTime);
        var command = new CreateContractCommand(Guid.NewGuid(), Guid.NewGuid(), today.AddDays(startOffsetDays), today.AddDays(endOffsetDays), 0);

        new CreateContractCommandValidator(clock).Validate(command).IsValid.Should().Be(valid);
    }
}
