using DormHub.Application.Features.Contracts.Commands;
using DormHub.Application.Features.Rooms.Commands;
using DormHub.Domain.Common;
using DormHub.Domain.Enums;
using Microsoft.EntityFrameworkCore;
namespace DormHub.Application.UnitTests;

public class ContractTransferTests
{
    private static async Task<DomainException> FailWith(Func<Task> act) =>
        (await FluentActions.Invoking(act).Should().ThrowAsync<DomainException>()).Which;

    /// <summary>Everything a failed transfer must leave untouched.</summary>
    private static async Task AssertNothingChangedAsync(TestHost host, Guid contractId, Guid sourceRoomId, Guid targetRoomId)
    {
        (await host.Db.Rooms.SingleAsync(r => r.Id == sourceRoomId)).CurrentOccupancy.Should().Be(1);
        (await host.Db.Rooms.SingleAsync(r => r.Id == targetRoomId)).CurrentOccupancy.Should().Be(0);
        (await host.Db.Contracts.SingleAsync(c => c.Id == contractId)).RoomId.Should().Be(sourceRoomId);
        var passes = await host.Db.GatePassQrs.ToListAsync();
        passes.Should().ContainSingle().Which.IsRevoked.Should().BeFalse();
        (await host.Db.RoomStays.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Transfer_ToRoomOfOtherGender_ThrowsAndChangesNothing()
    {
        var host = await TestHost.CreateAsync();
        var contract = await host.Db.Contracts.SingleAsync();
        var femaleRoom = await host.Db.Rooms.SingleAsync(r => r.GenderType == GenderType.Female);

        var ex = await FailWith(() => host.Sender.Send(new TransferRoomCommand(contract.Id, femaleRoom.Id)));

        ex.ErrorCode.Should().Be("ROOM_GENDER_MISMATCH");
        await AssertNothingChangedAsync(host, contract.Id, contract.RoomId, femaleRoom.Id);
    }

    [Fact]
    public async Task Transfer_ToRoomUnderMaintenance_ThrowsAndChangesNothing()
    {
        var host = await TestHost.CreateAsync();
        var contract = await host.Db.Contracts.SingleAsync();
        var target = await host.Db.Rooms.SingleAsync(r => r.RoomNumber == "204");
        await host.Sender.Send(new UpdateRoomStatusCommand(target.Id, true));

        var ex = await FailWith(() => host.Sender.Send(new TransferRoomCommand(contract.Id, target.Id)));

        ex.ErrorCode.Should().Be("ROOM_CAPACITY_EXCEEDED");
        await AssertNothingChangedAsync(host, contract.Id, contract.RoomId, target.Id);
    }

    [Fact]
    public async Task Transfer_ToTheCurrentRoom_ThrowsInvalidTransfer()
    {
        var host = await TestHost.CreateAsync();
        var contract = await host.Db.Contracts.SingleAsync();

        var ex = await FailWith(() => host.Sender.Send(new TransferRoomCommand(contract.Id, contract.RoomId)));

        ex.ErrorCode.Should().Be("INVALID_TRANSFER");
    }

    [Fact]
    public async Task Transfer_ToAvailableRoom_MovesTheStudentAndReplacesTheQr()
    {
        var host = await TestHost.CreateAsync();
        var contract = await host.Db.Contracts.SingleAsync();
        var oldRoomId = contract.RoomId;
        var target = await host.Db.Rooms.SingleAsync(r => r.RoomNumber == "204");
        var today = VietnamTime.Today(host.Clock.GetUtcNow().UtcDateTime);

        await host.Sender.Send(new TransferRoomCommand(contract.Id, target.Id));

        var oldRoom = await host.Db.Rooms.SingleAsync(r => r.Id == oldRoomId);
        oldRoom.CurrentOccupancy.Should().Be(0);
        oldRoom.Status.Should().Be(RoomStatus.Available);
        (await host.Db.Rooms.SingleAsync(r => r.Id == target.Id)).CurrentOccupancy.Should().Be(1);
        (await host.Db.Contracts.SingleAsync()).RoomId.Should().Be(target.Id);

        var passes = await host.Db.GatePassQrs.ToListAsync();
        passes.Should().HaveCount(2);
        passes.Count(p => p.IsRevoked).Should().Be(1);

        // the room history is what splits utility bills by days, so check it closely
        var stays = await host.Db.RoomStays.OrderBy(s => s.FromDate).ToListAsync();
        stays.Should().HaveCount(2);
        stays[0].RoomId.Should().Be(oldRoomId);
        stays[0].ToDate.Should().Be(today.AddDays(-1));
        stays[1].RoomId.Should().Be(target.Id);
        stays[1].FromDate.Should().Be(today);
        stays[1].ToDate.Should().Be(contract.EndDate);
        (await host.Db.AuditLogs.SingleAsync()).Action.Should().Be(nameof(TransferRoomCommand));
    }
}
