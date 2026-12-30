namespace DormHub.Application.Features.GatePasses.Commands;

public record ScanResult(string StudentName, string StudentCode, string RoomName, GateDirection Direction, DateTime ScannedAt, bool IsLateCurfew);
public record ScanGatePassQrCommand(string Token, GateDirection Direction) : ICommand<ScanResult>;

public class ScanGatePassQrCommandValidator : AbstractValidator<ScanGatePassQrCommand>
{
    public ScanGatePassQrCommandValidator() { RuleFor(x => x.Token).NotEmpty().MaximumLength(500); RuleFor(x => x.Direction).IsInEnum(); }
}

public class ScanGatePassQrCommandHandler(IApplicationDbContext db, IQrService qr, ICurrentUser me, TimeProvider clock)
    : IRequestHandler<ScanGatePassQrCommand, ScanResult>
{
    public async Task<ScanResult> Handle(ScanGatePassQrCommand r, CancellationToken ct)
    {
        var parts = r.Token.Trim().Split('.');
        if (parts.Length != 2 || !qr.Verify(parts[0], parts[1]))
            throw new DomainException("QR_INVALID_SIGNATURE", "This QR code is not genuine.", 403);
        var pass = await db.GatePassQrs.Include(p => p.Contract!).ThenInclude(c => c.Student)
            .Include(p => p.Contract!).ThenInclude(c => c.Room!).ThenInclude(x => x.Building)
            .FirstOrDefaultAsync(p => p.TokenPayload == parts[0], ct) ?? throw new NotFoundException("Gate pass");
        var now = clock.GetUtcNow().UtcDateTime;
        pass.EnsureValid(now);
        var lastSame = await db.GateAccessLogs.Where(l => l.GatePassQrId == pass.Id && l.Direction == r.Direction)
            .MaxAsync(l => (DateTime?)l.ScannedAt, ct);
        GateAccessLog.EnsureNoPassback(lastSame, now);

        var contract = pass.Contract!;
        var late = GateAccessLog.IsLate(r.Direction, now, contract.Room!.Building!.CurfewTime);
        db.GateAccessLogs.Add(new GateAccessLog
        { GatePassQrId = pass.Id, GuardUserId = me.Id!.Value, Direction = r.Direction, ScannedAt = now, IsLateCurfew = late });
        await db.SaveChangesAsync(ct);
        return new(contract.Student!.FullName, contract.Student.StudentCode,
            $"{contract.Room.Building.Code}-{contract.Room.RoomNumber}", r.Direction, now, late);
    }
}
