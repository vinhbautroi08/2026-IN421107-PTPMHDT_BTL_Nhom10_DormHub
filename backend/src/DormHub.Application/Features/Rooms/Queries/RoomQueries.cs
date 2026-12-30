namespace DormHub.Application.Features.Rooms.Queries;

public record RoomDto(Guid Id, Guid BuildingId, string BuildingName, string RoomNumber, int MaxCapacity, int CurrentOccupancy,
    GenderType GenderType, decimal MonthlyRentFee, RoomStatus Status);

public record GetAvailableRoomsQuery(Guid? BuildingId = null, GenderType? Gender = null, int? MinCapacity = null,
    decimal? MinFee = null, decimal? MaxFee = null, bool IncludeAll = false, int Page = 1, int PageSize = 10) : IQuery<PagedResult<RoomDto>>;

public class GetAvailableRoomsQueryHandler(IApplicationDbContext db, ICurrentUser me) : IRequestHandler<GetAvailableRoomsQuery, PagedResult<RoomDto>>
{
    public Task<PagedResult<RoomDto>> Handle(GetAvailableRoomsQuery r, CancellationToken ct)
    {
        var all = r.IncludeAll && me.Role is RoleType.Admin or RoleType.Manager;
        var q = db.Rooms.AsNoTracking().Where(x =>
            (all || x.Status == RoomStatus.Available) &&
            (r.BuildingId == null || x.BuildingId == r.BuildingId) &&
            (r.Gender == null || x.GenderType == r.Gender) &&
            (r.MinCapacity == null || x.MaxCapacity >= r.MinCapacity) &&
            (r.MinFee == null || x.MonthlyRentFee >= r.MinFee) &&
            (r.MaxFee == null || x.MonthlyRentFee <= r.MaxFee));
        return q.OrderBy(x => x.Building!.Code).ThenBy(x => x.RoomNumber)
            .Select(x => new RoomDto(x.Id, x.BuildingId, x.Building!.Name, x.RoomNumber, x.MaxCapacity, x.CurrentOccupancy,
                x.GenderType, x.MonthlyRentFee, x.Status))
            .ToPagedAsync(r.Page, r.PageSize, ct);
    }
}

public record GetRoomDetailQuery(Guid Id) : IQuery<RoomDto>;
public class GetRoomDetailQueryHandler(IApplicationDbContext db) : IRequestHandler<GetRoomDetailQuery, RoomDto>
{
    public async Task<RoomDto> Handle(GetRoomDetailQuery r, CancellationToken ct) =>
        await db.Rooms.AsNoTracking().Where(x => x.Id == r.Id)
            .Select(x => new RoomDto(x.Id, x.BuildingId, x.Building!.Name, x.RoomNumber, x.MaxCapacity, x.CurrentOccupancy,
                x.GenderType, x.MonthlyRentFee, x.Status))
            .FirstOrDefaultAsync(ct) ?? throw new NotFoundException("Room");
}

public record GetStudentsQuery(string? Search = null, int Page = 1, int PageSize = 10) : IQuery<PagedResult<Student>>;
public class GetStudentsQueryHandler(IApplicationDbContext db) : IRequestHandler<GetStudentsQuery, PagedResult<Student>>
{
    public Task<PagedResult<Student>> Handle(GetStudentsQuery r, CancellationToken ct) =>
        db.Students.AsNoTracking()
            .Where(s => r.Search == null || s.StudentCode.Contains(r.Search) || s.FullName.Contains(r.Search))
            .OrderBy(s => s.StudentCode).ToPagedAsync(r.Page, r.PageSize, ct);
}
