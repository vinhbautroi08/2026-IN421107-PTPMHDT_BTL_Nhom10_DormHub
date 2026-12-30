namespace DormHub.Application.Features.Rooms.Commands;

public record CreateRoomCommand(Guid BuildingId, string RoomNumber, int MaxCapacity, GenderType GenderType, decimal MonthlyRentFee) : ICommand<Guid>;
public record UpdateRoomCommand(Guid Id, int MaxCapacity, decimal MonthlyRentFee) : ICommand<bool>;
public record UpdateRoomStatusCommand(Guid Id, bool Maintenance) : ICommand<bool>;
public record DeleteRoomCommand(Guid Id) : ICommand<bool>;

public class CreateRoomCommandValidator : AbstractValidator<CreateRoomCommand>
{
    public CreateRoomCommandValidator()
    {
        RuleFor(x => x.BuildingId).NotEmpty();
        RuleFor(x => x.RoomNumber).NotEmpty().MaximumLength(20);
        RuleFor(x => x.MaxCapacity).InclusiveBetween(1, 20);
        RuleFor(x => x.MonthlyRentFee).GreaterThanOrEqualTo(0);
    }
}

public class CreateRoomCommandHandler(IApplicationDbContext db) : IRequestHandler<CreateRoomCommand, Guid>
{
    public async Task<Guid> Handle(CreateRoomCommand r, CancellationToken ct)
    {
        var building = await db.Buildings.FirstOrDefaultAsync(b => b.Id == r.BuildingId, ct) ?? throw new NotFoundException("Building");
        if (building.GenderPolicy != GenderType.Mixed && building.GenderPolicy != r.GenderType)
            throw new DomainException("ROOM_GENDER_MISMATCH", "Room gender does not match the building policy.", 422);
        if (await db.Rooms.AnyAsync(x => x.BuildingId == r.BuildingId && x.RoomNumber == r.RoomNumber, ct))
            throw new DomainException("DUPLICATE_ROOM_NUMBER", "Room number already exists in this building.", 409);
        var room = Room.Create(r.BuildingId, r.RoomNumber, r.MaxCapacity, r.GenderType, r.MonthlyRentFee);
        db.Rooms.Add(room);
        await db.SaveChangesAsync(ct);
        return room.Id;
    }
}

public class UpdateRoomCommandHandler(IApplicationDbContext db) : IRequestHandler<UpdateRoomCommand, bool>
{
    public async Task<bool> Handle(UpdateRoomCommand r, CancellationToken ct)
    {
        var room = await db.Rooms.FirstOrDefaultAsync(x => x.Id == r.Id, ct) ?? throw new NotFoundException("Room");
        room.ChangeCapacity(r.MaxCapacity);
        room.MonthlyRentFee = r.MonthlyRentFee;
        await db.SaveChangesAsync(ct);
        return true;
    }
}

public class UpdateRoomStatusCommandHandler(IApplicationDbContext db) : IRequestHandler<UpdateRoomStatusCommand, bool>
{
    public async Task<bool> Handle(UpdateRoomStatusCommand r, CancellationToken ct)
    {
        var room = await db.Rooms.FirstOrDefaultAsync(x => x.Id == r.Id, ct) ?? throw new NotFoundException("Room");
        room.SetMaintenance(r.Maintenance);
        await db.SaveChangesAsync(ct);
        return true;
    }
}

public class DeleteRoomCommandHandler(IApplicationDbContext db) : IRequestHandler<DeleteRoomCommand, bool>
{
    public async Task<bool> Handle(DeleteRoomCommand r, CancellationToken ct)
    {
        var room = await db.Rooms.FirstOrDefaultAsync(x => x.Id == r.Id, ct) ?? throw new NotFoundException("Room");
        if (await db.RoomStays.AnyAsync(s => s.RoomId == r.Id, ct) || await db.MeterReadings.AnyAsync(m => m.RoomId == r.Id, ct))
            throw new DomainException("ROOM_HAS_HISTORY", "A room with contracts or readings cannot be deleted.", 409);
        db.Rooms.Remove(room);
        await db.SaveChangesAsync(ct);
        return true;
    }
}
