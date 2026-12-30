namespace DormHub.Application.Features.GatePasses.Commands;

/// <summary>Student reports a leaked QR: revoke it and issue a new one.</summary>
public record RegenerateGatePassQrCommand : ICommand<bool>;

public class RegenerateGatePassQrCommandHandler(IApplicationDbContext db, IQrService qr, ICurrentUser me) : IRequestHandler<RegenerateGatePassQrCommand, bool>
{
    public async Task<bool> Handle(RegenerateGatePassQrCommand r, CancellationToken ct)
    {
        var contract = await db.Contracts.FirstOrDefaultAsync(c => c.Student!.UserId == me.Id && c.Status == ContractStatus.Active, ct)
            ?? throw new NotFoundException("Active contract");
        foreach (var old in await db.GatePassQrs.Where(p => p.ContractId == contract.Id && !p.IsRevoked).ToListAsync(ct)) old.Revoke();
        var (payload, signature) = qr.Sign(contract.Id);
        var pass = new GatePassQr { ContractId = contract.Id, TokenPayload = payload, SignatureHash = signature };
        pass.SyncExpiry(contract.EndDate);
        db.GatePassQrs.Add(pass);
        await db.SaveChangesAsync(ct);
        return true;
    }
}
