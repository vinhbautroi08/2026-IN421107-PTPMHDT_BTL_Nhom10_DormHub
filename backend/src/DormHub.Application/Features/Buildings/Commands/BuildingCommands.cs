namespace DormHub.Application.Features.Buildings.Commands;

public record CreateBuildingCommand(string Code, string Name, GenderType GenderPolicy, TimeOnly CurfewTime) : ICommand<Guid>;
public record UpdateBuildingCommand(Guid Id, string Name, TimeOnly CurfewTime) : ICommand<bool>;
public record DeleteBuildingCommand(Guid Id) : ICommand<bool>;

public class CreateBuildingCommandValidator : AbstractValidator<CreateBuildingCommand>
{
    public CreateBuildingCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(10);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.GenderPolicy).IsInEnum();
    }
}

public class CreateBuildingCommandHandler(IApplicationDbContext db) : IRequestHandler<CreateBuildingCommand, Guid>
{
    public async Task<Guid> Handle(CreateBuildingCommand r, CancellationToken ct)
    {
        if (await db.Buildings.AnyAsync(b => b.Code == r.Code, ct))
            throw new DomainException("DUPLICATE_BUILDING_CODE", "Building code already exists.", 409);
        var building = new Building { Code = r.Code, Name = r.Name, GenderPolicy = r.GenderPolicy, CurfewTime = r.CurfewTime };
        db.Buildings.Add(building);
        await db.SaveChangesAsync(ct);
        return building.Id;
    }
}

public class UpdateBuildingCommandHandler(IApplicationDbContext db) : IRequestHandler<UpdateBuildingCommand, bool>
{
    public async Task<bool> Handle(UpdateBuildingCommand r, CancellationToken ct)
    {
        var b = await db.Buildings.FirstOrDefaultAsync(x => x.Id == r.Id, ct) ?? throw new NotFoundException("Building");
        (b.Name, b.CurfewTime) = (r.Name, r.CurfewTime);
        await db.SaveChangesAsync(ct);
        return true;
    }
}

public class DeleteBuildingCommandHandler(IApplicationDbContext db) : IRequestHandler<DeleteBuildingCommand, bool>
{
    public async Task<bool> Handle(DeleteBuildingCommand r, CancellationToken ct)
    {
        var b = await db.Buildings.FirstOrDefaultAsync(x => x.Id == r.Id, ct) ?? throw new NotFoundException("Building");
        if (await db.Rooms.AnyAsync(x => x.BuildingId == r.Id, ct))
            throw new DomainException("BUILDING_HAS_ROOMS", "Delete the rooms first.", 409);
        db.Buildings.Remove(b);
        await db.SaveChangesAsync(ct);
        return true;
    }
}
