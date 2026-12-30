namespace DormHub.Application.Features.Contracts.Queries;

public record ContractDto(Guid Id, string ContractCode, Guid StudentId, string StudentCode, string StudentName, Guid RoomId,
    string RoomName, DateOnly StartDate, DateOnly EndDate, decimal DepositAmount, ContractStatus Status);

internal static class ContractProjection
{
    public static IQueryable<ContractDto> ToDto(this IQueryable<Contract> q) => q.Select(c => new ContractDto(
        c.Id, c.ContractCode, c.StudentId, c.Student!.StudentCode, c.Student.FullName, c.RoomId,
        c.Room!.Building!.Code + "-" + c.Room.RoomNumber, c.StartDate, c.EndDate, c.DepositAmount, c.Status));
}

public record GetContractsQuery(ContractStatus? Status = null, int Page = 1, int PageSize = 10) : IQuery<PagedResult<ContractDto>>;
public class GetContractsQueryHandler(IApplicationDbContext db) : IRequestHandler<GetContractsQuery, PagedResult<ContractDto>>
{
    public Task<PagedResult<ContractDto>> Handle(GetContractsQuery r, CancellationToken ct) =>
        db.Contracts.AsNoTracking().Where(c => r.Status == null || c.Status == r.Status)
            .OrderByDescending(c => c.StartDate).ThenBy(c => c.ContractCode).ToDto().ToPagedAsync(r.Page, r.PageSize, ct);
}

public record GetContractByIdQuery(Guid Id) : IQuery<ContractDto>;
public class GetContractByIdQueryHandler(IApplicationDbContext db, ICurrentUser me) : IRequestHandler<GetContractByIdQuery, ContractDto>
{
    public async Task<ContractDto> Handle(GetContractByIdQuery r, CancellationToken ct)
    {
        var staff = me.Role is RoleType.Admin or RoleType.Manager;
        return await db.Contracts.AsNoTracking().Where(c => c.Id == r.Id && (staff || c.Student!.UserId == me.Id))
            .ToDto().FirstOrDefaultAsync(ct) ?? throw new NotFoundException("Contract");
    }
}

public record GetMyActiveContractQuery : IQuery<ContractDto?>;
public class GetMyActiveContractQueryHandler(IApplicationDbContext db, ICurrentUser me) : IRequestHandler<GetMyActiveContractQuery, ContractDto?>
{
    public Task<ContractDto?> Handle(GetMyActiveContractQuery r, CancellationToken ct) =>
        db.Contracts.AsNoTracking().Where(c => c.Student!.UserId == me.Id && c.Status == ContractStatus.Active)
            .ToDto().FirstOrDefaultAsync(ct);
}
