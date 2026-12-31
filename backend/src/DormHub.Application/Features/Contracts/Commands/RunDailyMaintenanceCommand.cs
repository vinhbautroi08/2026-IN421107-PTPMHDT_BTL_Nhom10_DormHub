namespace DormHub.Application.Features.Contracts.Commands;

/// <summary>Expires finished contracts (which revokes their QR) and penalises overdue bills. Safe to repeat.</summary>
public record RunDailyMaintenanceCommand : ICommand<bool>;

public class RunDailyMaintenanceCommandHandler(IApplicationDbContext db, TimeProvider clock, BillingOptions billing) : IRequestHandler<RunDailyMaintenanceCommand, bool>
{
    public async Task<bool> Handle(RunDailyMaintenanceCommand r, CancellationToken ct)
    {
        var today = VietnamTime.Today(clock.GetUtcNow().UtcDateTime);
        var ended = await db.Contracts.Include(c => c.Stays).Include(c => c.Room)
            .Where(c => c.Status == ContractStatus.Active && c.EndDate < today).ToListAsync(ct);
        ended.ForEach(c => c.Expire(c.Room!));
        var overdue = await db.UtilityBills.Include(b => b.Shares)
            .Where(b => b.Status == BillStatus.Unpaid && b.DueDate < today).ToListAsync(ct);
        overdue.ForEach(b => b.ApplyLatePenalty(today, billing.LatePenaltyRate));
        await db.SaveChangesAsync(ct);
        return true;
    }
}
