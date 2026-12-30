namespace DormHub.Application.Features.GatePasses.Queries;

public record MyQrDto(string StudentName, string StudentCode, string RoomName, string Token, string PngBase64, DateTime ExpiresAt);
public record GetMyGatePassQrQuery : IQuery<MyQrDto>;
public class GetMyGatePassQrQueryHandler(IApplicationDbContext db, IQrService qr, ICurrentUser me, TimeProvider clock)
    : IRequestHandler<GetMyGatePassQrQuery, MyQrDto>
{
    public async Task<MyQrDto> Handle(GetMyGatePassQrQuery r, CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var pass = await db.GatePassQrs.AsNoTracking()
            .Include(p => p.Contract!).ThenInclude(c => c.Student)
            .Include(p => p.Contract!).ThenInclude(c => c.Room!).ThenInclude(x => x.Building)
            .Where(p => p.Contract!.Student!.UserId == me.Id && !p.IsRevoked && p.ExpiresAt >= now)
            .FirstOrDefaultAsync(ct) ?? throw new NotFoundException("Valid gate pass");
        var c = pass.Contract!;
        return new(c.Student!.FullName, c.Student.StudentCode, $"{c.Room!.Building!.Code}-{c.Room.RoomNumber}",
            pass.Token, qr.RenderPngBase64(pass.Token), pass.ExpiresAt);
    }
}

public record GateLogDto(Guid Id, string StudentName, string StudentCode, GateDirection Direction, DateTime ScannedAt, bool IsLateCurfew);
public record GetGateAccessLogsQuery(int Page = 1, int PageSize = 10) : IQuery<PagedResult<GateLogDto>>;
public class GetGateAccessLogsQueryHandler(IApplicationDbContext db, ICurrentUser me) : IRequestHandler<GetGateAccessLogsQuery, PagedResult<GateLogDto>>
{
    public Task<PagedResult<GateLogDto>> Handle(GetGateAccessLogsQuery r, CancellationToken ct)
    {
        var q = db.GateAccessLogs.AsNoTracking();
        if (me.Role == RoleType.Student) q = q.Where(l => l.GatePassQr!.Contract!.Student!.UserId == me.Id);
        return q.OrderByDescending(l => l.ScannedAt).Select(l => new GateLogDto(l.Id, l.GatePassQr!.Contract!.Student!.FullName,
            l.GatePassQr.Contract.Student.StudentCode, l.Direction, l.ScannedAt, l.IsLateCurfew)).ToPagedAsync(r.Page, r.PageSize, ct);
    }
}
