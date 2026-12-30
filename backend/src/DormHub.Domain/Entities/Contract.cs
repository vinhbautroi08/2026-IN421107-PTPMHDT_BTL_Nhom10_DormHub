using DormHub.Domain.Common;
using DormHub.Domain.Enums;
namespace DormHub.Domain.Entities;

public sealed record ContractCreatedEvent(Guid ContractId, DateOnly EndDate) : IDomainEvent;
public sealed record ContractRenewedEvent(Guid ContractId, DateOnly EndDate) : IDomainEvent;
public sealed record ContractRoomTransferredEvent(Guid ContractId, DateOnly EndDate) : IDomainEvent;
public sealed record ContractTerminatedEvent(Guid ContractId) : IDomainEvent;

/// <summary>Room history, used to split utility bills by actual days.</summary>
public class RoomStay : BaseEntity
{
    public Guid ContractId { get; init; }
    public Guid StudentId { get; init; }
    public Guid RoomId { get; init; }
    public DateOnly FromDate { get; init; }
    public DateOnly ToDate { get; set; } // inclusive
}

public class Contract : BaseEntity
{
    public required string ContractCode { get; init; }
    public Guid StudentId { get; init; }
    public Student? Student { get; set; }
    public Guid RoomId { get; private set; }
    public Room? Room { get; set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public decimal DepositAmount { get; private set; }
    public ContractStatus Status { get; private set; } = ContractStatus.Active;
    public string? TerminationReason { get; private set; }
    public List<RoomStay> Stays { get; } = [];

    public static Contract Create(string code, Student student, Room room, DateOnly start, DateOnly end, decimal deposit)
    {
        if (end <= start) throw new DomainException("INVALID_CONTRACT_PERIOD", "End date must be after start date.");
        room.IncrementOccupancy(student.Gender);
        var c = new Contract
        {
            ContractCode = code, StudentId = student.Id, RoomId = room.Id,
            StartDate = start, EndDate = end, DepositAmount = deposit
        };
        c.Stays.Add(new RoomStay { ContractId = c.Id, StudentId = student.Id, RoomId = room.Id, FromDate = start, ToDate = end });
        c.Raise(new ContractCreatedEvent(c.Id, end));
        return c;
    }

    public void Renew(DateOnly newEndDate)
    {
        EnsureActive();
        if (newEndDate <= EndDate) throw new DomainException("INVALID_CONTRACT_PERIOD", "New end date must be later.");
        var current = Stays.Single(s => s.RoomId == RoomId && s.ToDate == EndDate);
        current.ToDate = EndDate = newEndDate;
        Raise(new ContractRenewedEvent(Id, newEndDate));
    }

    /// <summary>Returns the new stay. Both rooms' occupancy is updated here.</summary>
    public RoomStay TransferTo(Room source, Room target, Student student, DateOnly today)
    {
        EnsureActive();
        if (source.Id != RoomId || target.Id == RoomId)
            throw new DomainException("INVALID_TRANSFER", "Choose a room other than the current one.");
        var current = Stays.Single(s => s.RoomId == RoomId && s.ToDate == EndDate);
        var from = today > current.FromDate ? today : current.FromDate;
        target.IncrementOccupancy(student.Gender);
        source.DecrementOccupancy();
        current.ToDate = from.AddDays(-1); // same-day move gives an empty stay
        var next = new RoomStay { ContractId = Id, StudentId = StudentId, RoomId = target.Id, FromDate = from, ToDate = EndDate };
        Stays.Add(next);
        RoomId = target.Id;
        Room = target;
        Raise(new ContractRoomTransferredEvent(Id, EndDate));
        return next;
    }

    /// <summary>BR-06.</summary>
    public void Terminate(string reason, bool hasDebt, bool force, Room room, DateOnly today)
    {
        EnsureActive();
        if (hasDebt && !force)
            throw new DomainException("UNPAID_BILLS_EXIST", "The student still has unpaid utility bills.", 409);
        Close(ContractStatus.Terminated, room, today);
        TerminationReason = reason;
    }

    public void Expire(Room room) => Close(ContractStatus.Expired, room, EndDate);

    private void Close(ContractStatus status, Room room, DateOnly lastDay)
    {
        EnsureActive();
        foreach (var s in Stays.Where(s => s.ToDate > lastDay)) s.ToDate = lastDay;
        Status = status;
        room.DecrementOccupancy();
        Raise(new ContractTerminatedEvent(Id));
    }

    private void EnsureActive()
    {
        if (Status != ContractStatus.Active)
            throw new DomainException("CONTRACT_NOT_ACTIVE", "The contract is no longer active.", 409);
    }
}
