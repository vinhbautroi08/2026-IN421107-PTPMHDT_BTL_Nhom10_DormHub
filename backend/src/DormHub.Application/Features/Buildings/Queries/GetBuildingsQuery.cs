namespace DormHub.Application.Features.Buildings.Queries;

public record GetBuildingsQuery : IQuery<List<Building>>;
public class GetBuildingsQueryHandler(IApplicationDbContext db) : IRequestHandler<GetBuildingsQuery, List<Building>>
{
    public Task<List<Building>> Handle(GetBuildingsQuery r, CancellationToken ct) =>
        db.Buildings.AsNoTracking().OrderBy(b => b.Code).ToListAsync(ct);
}
