namespace DormHub.Application.Features.Contracts.Commands;

public record CreateContractCommand(Guid StudentId, Guid RoomId, DateOnly StartDate, DateOnly EndDate, decimal DepositAmount)
    : ICommand<Guid>, IAuditableCommand
{
    Guid? IAuditableCommand.EntityId => StudentId;
}

public class CreateContractCommandValidator : AbstractValidator<CreateContractCommand>
{
    public CreateContractCommandValidator(TimeProvider clock)
    {
        RuleFor(x => x.StudentId).NotEmpty();
        RuleFor(x => x.RoomId).NotEmpty();
        RuleFor(x => x.EndDate).GreaterThan(x => x.StartDate)
            .GreaterThan(_ => VietnamTime.Today(clock.GetUtcNow().UtcDateTime));
        RuleFor(x => x.DepositAmount).GreaterThanOrEqualTo(0);
    }
}

public class CreateContractCommandHandler(IApplicationDbContext db) : IRequestHandler<CreateContractCommand, Guid>
{
    public async Task<Guid> Handle(CreateContractCommand r, CancellationToken ct)
    {
        var student = await db.Students.FirstOrDefaultAsync(s => s.Id == r.StudentId, ct) ?? throw new NotFoundException("Student");
        var room = await db.Rooms.FirstOrDefaultAsync(x => x.Id == r.RoomId, ct) ?? throw new NotFoundException("Room");
        if (await db.Contracts.AnyAsync(c => c.StudentId == r.StudentId && c.Status == ContractStatus.Active, ct)) // BR-02
            throw new DomainException("STUDENT_ALREADY_HAS_ACTIVE_CONTRACT", "The student already has an active contract.", 409);

        var code = $"HD-{student.StudentCode}-{Guid.NewGuid().ToString()[..6].ToUpperInvariant()}";
        var contract = Contract.Create(code, student, room, r.StartDate, r.EndDate, r.DepositAmount);
        db.Contracts.Add(contract);
        await db.SaveChangesAsync(ct); // publishes ContractCreatedEvent in the same transaction
        return contract.Id;
    }
}
