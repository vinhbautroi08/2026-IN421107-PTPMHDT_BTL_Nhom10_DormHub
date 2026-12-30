namespace DormHub.Application.Features.Contracts.Commands;

public record TransferRoomCommand(Guid ContractId, Guid TargetRoomId) : ICommand<bool>, IAuditableCommand
{
    Guid? IAuditableCommand.EntityId => ContractId;
}

public class TransferRoomCommandValidator : AbstractValidator<TransferRoomCommand>
{
    public TransferRoomCommandValidator() { RuleFor(x => x.ContractId).NotEmpty(); RuleFor(x => x.TargetRoomId).NotEmpty(); }
}

public class TransferRoomCommandHandler(IApplicationDbContext db, TimeProvider clock) : IRequestHandler<TransferRoomCommand, bool>
{
    public async Task<bool> Handle(TransferRoomCommand r, CancellationToken ct)
    {
        await using var tx = await db.BeginTransactionAsync(ct);
        var contract = await db.Contracts.Include(c => c.Stays).Include(c => c.Student).Include(c => c.Room)
            .FirstOrDefaultAsync(c => c.Id == r.ContractId, ct) ?? throw new NotFoundException("Contract");
        var target = await db.Rooms.FirstOrDefaultAsync(x => x.Id == r.TargetRoomId, ct) ?? throw new NotFoundException("Room");
        var stay = contract.TransferTo(contract.Room!, target, contract.Student!, VietnamTime.Today(clock.GetUtcNow().UtcDateTime));
        db.RoomStays.Add(stay);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return true;
    }
}
