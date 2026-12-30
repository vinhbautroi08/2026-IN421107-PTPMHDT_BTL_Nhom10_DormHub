namespace DormHub.Application.Features.Contracts.Commands;

public record RenewContractCommand(Guid ContractId, DateOnly NewEndDate) : ICommand<bool>, IAuditableCommand
{
    Guid? IAuditableCommand.EntityId => ContractId;
}

public class RenewContractCommandValidator : AbstractValidator<RenewContractCommand>
{
    public RenewContractCommandValidator() { RuleFor(x => x.ContractId).NotEmpty(); RuleFor(x => x.NewEndDate).NotEmpty(); }
}

public class RenewContractCommandHandler(IApplicationDbContext db) : IRequestHandler<RenewContractCommand, bool>
{
    public async Task<bool> Handle(RenewContractCommand r, CancellationToken ct)
    {
        var contract = await db.Contracts.Include(c => c.Stays).FirstOrDefaultAsync(c => c.Id == r.ContractId, ct)
            ?? throw new NotFoundException("Contract");
        contract.Renew(r.NewEndDate);
        await db.SaveChangesAsync(ct);
        return true;
    }
}
