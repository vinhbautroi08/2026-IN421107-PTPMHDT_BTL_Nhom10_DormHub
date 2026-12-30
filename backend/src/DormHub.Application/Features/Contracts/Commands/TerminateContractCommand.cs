namespace DormHub.Application.Features.Contracts.Commands;

public record TerminateContractCommand(Guid ContractId, string Reason, bool Force) : ICommand<bool>, IAuditableCommand
{
    Guid? IAuditableCommand.EntityId => ContractId;
}

public class TerminateContractCommandValidator : AbstractValidator<TerminateContractCommand>
{
    public TerminateContractCommandValidator() { RuleFor(x => x.ContractId).NotEmpty(); RuleFor(x => x.Reason).NotEmpty().MaximumLength(500); }
}

public class TerminateContractCommandHandler(IApplicationDbContext db, ICurrentUser me, TimeProvider clock) : IRequestHandler<TerminateContractCommand, bool>
{
    public async Task<bool> Handle(TerminateContractCommand r, CancellationToken ct)
    {
        if (r.Force && me.Role != RoleType.Admin)
            throw new DomainException("FORCE_REQUIRES_ADMIN", "Only an Admin can force termination.", 403);
        var contract = await db.Contracts.Include(c => c.Stays).Include(c => c.Room)
            .FirstOrDefaultAsync(c => c.Id == r.ContractId, ct) ?? throw new NotFoundException("Contract");
        var hasDebt = await db.UtilityBills.AnyAsync(b => b.Status != BillStatus.Paid &&
            b.Shares.Any(s => s.StudentId == contract.StudentId && s.PaidAmount < s.Amount), ct);
        contract.Terminate(r.Reason, hasDebt, r.Force, contract.Room!, VietnamTime.Today(clock.GetUtcNow().UtcDateTime));
        await db.SaveChangesAsync(ct);
        return true;
    }
}
