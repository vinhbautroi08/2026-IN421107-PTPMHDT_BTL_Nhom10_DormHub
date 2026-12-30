namespace DormHub.Application.Features.Utilities.Commands;

public record RecordPaymentCommand(Guid BillId, decimal Amount, PaymentMethod Method, Guid? StudentId) : ICommand<string>, IAuditableCommand
{
    Guid? IAuditableCommand.EntityId => BillId;
}

public class RecordPaymentCommandValidator : AbstractValidator<RecordPaymentCommand>
{
    public RecordPaymentCommandValidator()
    {
        RuleFor(x => x.BillId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0);
        RuleFor(x => x.Method).IsInEnum();
    }
}

public class RecordPaymentCommandHandler(IApplicationDbContext db, TimeProvider clock) : IRequestHandler<RecordPaymentCommand, string>
{
    public async Task<string> Handle(RecordPaymentCommand r, CancellationToken ct)
    {
        var bill = await db.UtilityBills.Include(b => b.Shares).Include(b => b.Payments)
            .FirstOrDefaultAsync(b => b.Id == r.BillId, ct) ?? throw new NotFoundException("Bill");
        var payment = bill.RecordPayment(r.Amount, r.StudentId, r.Method, clock.GetUtcNow().UtcDateTime);
        await db.SaveChangesAsync(ct);
        return payment.ReceiptNo;
    }
}
