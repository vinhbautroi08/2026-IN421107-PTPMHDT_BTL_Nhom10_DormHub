namespace DormHub.Application.Features.GatePasses.Commands;

/// <summary>BR-03: keeps gate passes in step with the contract.</summary>
public class GatePassEventHandlers(IApplicationDbContext db, IQrService qr) :
    INotificationHandler<DomainEventNotification<ContractCreatedEvent>>,
    INotificationHandler<DomainEventNotification<ContractRenewedEvent>>,
    INotificationHandler<DomainEventNotification<ContractRoomTransferredEvent>>,
    INotificationHandler<DomainEventNotification<ContractTerminatedEvent>>
{
    public Task Handle(DomainEventNotification<ContractCreatedEvent> n, CancellationToken ct)
    {
        Issue(n.Event.ContractId, n.Event.EndDate);
        return Task.CompletedTask;
    }

    public async Task Handle(DomainEventNotification<ContractRenewedEvent> n, CancellationToken ct)
    {
        foreach (var pass in await ActiveAsync(n.Event.ContractId, ct)) pass.SyncExpiry(n.Event.EndDate);
    }

    public async Task Handle(DomainEventNotification<ContractRoomTransferredEvent> n, CancellationToken ct)
    {
        foreach (var pass in await ActiveAsync(n.Event.ContractId, ct)) pass.Revoke();
        Issue(n.Event.ContractId, n.Event.EndDate);
    }

    public async Task Handle(DomainEventNotification<ContractTerminatedEvent> n, CancellationToken ct)
    {
        foreach (var pass in await ActiveAsync(n.Event.ContractId, ct)) pass.Revoke();
    }

    private Task<List<GatePassQr>> ActiveAsync(Guid contractId, CancellationToken ct) =>
        db.GatePassQrs.Where(p => p.ContractId == contractId && !p.IsRevoked).ToListAsync(ct);

    private void Issue(Guid contractId, DateOnly endDate)
    {
        var (payload, signature) = qr.Sign(contractId);
        var pass = new GatePassQr { ContractId = contractId, TokenPayload = payload, SignatureHash = signature };
        pass.SyncExpiry(endDate);
        db.GatePassQrs.Add(pass);
    }
}
