using DormHub.Domain.Common;
using DormHub.Domain.Entities;
using DormHub.Domain.Enums;
namespace DormHub.Domain.UnitTests;

/// <summary>Pure domain rules: no database, no DI.</summary>
public class RoomCapacityTests
{
    private static Room NewRoom(int capacity = 1, GenderType gender = GenderType.Male) =>
        Room.Create(Guid.NewGuid(), "101", capacity, gender, 300_000);

    [Fact]
    public void DecrementOccupancy_WhenRoomWasFull_MakesItAvailableAgain()
    {
        var room = NewRoom();
        room.IncrementOccupancy(GenderType.Male);
        room.Status.Should().Be(RoomStatus.Full);

        room.DecrementOccupancy();

        room.CurrentOccupancy.Should().Be(0);
        room.Status.Should().Be(RoomStatus.Available);
    }

    [Fact]
    public void DecrementOccupancy_WhenAlreadyEmpty_DoesNotGoNegative()
    {
        var room = NewRoom();
        room.DecrementOccupancy();
        room.CurrentOccupancy.Should().Be(0);
    }

    [Fact]
    public void ChangeCapacity_BelowCurrentOccupancy_ThrowsInvalidCapacity()
    {
        var room = NewRoom(4);
        room.IncrementOccupancy(GenderType.Male);
        room.IncrementOccupancy(GenderType.Male);

        room.Invoking(r => r.ChangeCapacity(1)).Should().Throw<DomainException>().Which.ErrorCode.Should().Be("INVALID_CAPACITY");
        room.MaxCapacity.Should().Be(4); // unchanged after the failed call
    }

    [Fact]
    public void ChangeCapacity_ToExactlyTheOccupancy_MakesTheRoomFull()
    {
        var room = NewRoom(4);
        room.IncrementOccupancy(GenderType.Male);
        room.IncrementOccupancy(GenderType.Male);

        room.ChangeCapacity(2);

        room.Status.Should().Be(RoomStatus.Full);
    }

    [Fact]
    public void ChangeCapacity_ToZero_ThrowsInvalidCapacity() =>
        NewRoom(4).Invoking(r => r.ChangeCapacity(0)).Should().Throw<DomainException>().Which.ErrorCode.Should().Be("INVALID_CAPACITY");

    [Fact]
    public void Create_WithMixedGender_ThrowsInvalidRoomGender() =>
        FluentActions.Invoking(() => NewRoom(4, GenderType.Mixed)).Should().Throw<DomainException>()
            .Which.ErrorCode.Should().Be("INVALID_ROOM_GENDER");

    [Fact]
    public void Create_WithZeroCapacity_ThrowsInvalidCapacity() =>
        FluentActions.Invoking(() => NewRoom(0)).Should().Throw<DomainException>().Which.ErrorCode.Should().Be("INVALID_CAPACITY");

    [Fact]
    public void Maintenance_BlocksNewOccupants_AndReopeningRecomputesTheStatus()
    {
        var room = NewRoom(2);
        room.SetMaintenance(true);
        room.Status.Should().Be(RoomStatus.Maintenance);
        room.CanAccept(GenderType.Male).Should().BeFalse();
        room.Invoking(r => r.IncrementOccupancy(GenderType.Male)).Should().Throw<RoomCapacityExceededException>();

        room.SetMaintenance(false);
        room.Status.Should().Be(RoomStatus.Available);
    }

    [Fact]
    public void Maintenance_OnAFullRoom_ReturnsToFullWhenReopened()
    {
        var room = NewRoom();
        room.IncrementOccupancy(GenderType.Male);

        room.SetMaintenance(true);
        room.SetMaintenance(false);

        room.Status.Should().Be(RoomStatus.Full);
    }

    [Fact]
    public void Maintenance_WhenAStudentLeavesDuringIt_KeepsTheStatusUntilReopened()
    {
        var room = NewRoom();
        room.IncrementOccupancy(GenderType.Male);
        room.SetMaintenance(true);

        room.DecrementOccupancy();
        room.Status.Should().Be(RoomStatus.Maintenance); // leaving must not reopen the room by itself

        room.SetMaintenance(false);
        room.Status.Should().Be(RoomStatus.Available);
    }

    [Fact]
    public void CanAccept_ChecksGenderStatusAndFreeBeds()
    {
        var room = NewRoom(1);
        room.CanAccept(GenderType.Male).Should().BeTrue();
        room.CanAccept(GenderType.Female).Should().BeFalse();
        room.IncrementOccupancy(GenderType.Male);
        room.CanAccept(GenderType.Male).Should().BeFalse();
    }
}
