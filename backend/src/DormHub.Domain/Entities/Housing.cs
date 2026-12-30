using DormHub.Domain.Common;
using DormHub.Domain.Enums;
namespace DormHub.Domain.Entities;

public class Building : BaseEntity
{
    public required string Code { get; set; }
    public required string Name { get; set; }
    public GenderType GenderPolicy { get; set; }
    public TimeOnly CurfewTime { get; set; } = new(22, 30);
}

public class Room : BaseEntity
{
    public Guid BuildingId { get; init; }
    public Building? Building { get; set; }
    public required string RoomNumber { get; set; }
    public int MaxCapacity { get; private set; }
    public int CurrentOccupancy { get; private set; }
    public GenderType GenderType { get; private set; }
    public decimal MonthlyRentFee { get; set; }
    public RoomStatus Status { get; private set; } = RoomStatus.Available;
    public uint Version { get; private set; } // PostgreSQL xmin

    public static Room Create(Guid buildingId, string number, int capacity, GenderType gender, decimal fee)
    {
        if (gender == GenderType.Mixed) throw new DomainException("INVALID_ROOM_GENDER", "A room must be Male or Female.");
        var room = new Room { BuildingId = buildingId, RoomNumber = number, GenderType = gender, MonthlyRentFee = fee };
        room.ChangeCapacity(capacity);
        return room;
    }

    public void ChangeCapacity(int capacity)
    {
        if (capacity < 1 || capacity < CurrentOccupancy)
            throw new DomainException("INVALID_CAPACITY", "Capacity cannot be lower than the current occupancy.");
        MaxCapacity = capacity;
        RefreshStatus();
    }

    public void SetMaintenance(bool on)
    {
        Status = on ? RoomStatus.Maintenance : RoomStatus.Available;
        if (!on) RefreshStatus();
    }

    public bool CanAccept(GenderType gender) =>
        Status == RoomStatus.Available && CurrentOccupancy < MaxCapacity && gender == GenderType;

    /// <summary>BR-04 and BR-01.</summary>
    public void IncrementOccupancy(GenderType gender)
    {
        if (gender != GenderType)
            throw new DomainException("ROOM_GENDER_MISMATCH", $"Room {RoomNumber} is for {GenderType} students.", 422);
        if (!CanAccept(gender)) throw new RoomCapacityExceededException(RoomNumber, MaxCapacity);
        CurrentOccupancy++;
        RefreshStatus();
    }

    public void DecrementOccupancy()
    {
        if (CurrentOccupancy > 0) CurrentOccupancy--;
        RefreshStatus();
    }

    private void RefreshStatus()
    {
        if (Status == RoomStatus.Maintenance) return;
        Status = CurrentOccupancy >= MaxCapacity ? RoomStatus.Full : RoomStatus.Available;
    }
}

public class Student : BaseEntity
{
    public Guid? UserId { get; set; }
    public required string StudentCode { get; set; }
    public required string FullName { get; set; }
    public GenderType Gender { get; set; }
    public string Faculty { get; set; } = "";
    public string Phone { get; set; } = "";
    public string CitizenId { get; set; } = "";
}
