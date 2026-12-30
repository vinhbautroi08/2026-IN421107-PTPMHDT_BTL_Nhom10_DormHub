namespace DormHub.Application.Features.Dashboard.Queries;

public record OccupancyDto(string Building, int Occupied, int Capacity);
public record MonthlyMoneyDto(string Month, decimal Collected, decimal Outstanding);
public record LateStudentDto(string StudentCode, string StudentName, int Count);
public record DashboardSummaryDto(List<OccupancyDto> Occupancy, List<MonthlyMoneyDto> Money, List<LateStudentDto> TopLate);
public record GetDashboardSummaryQuery : IQuery<DashboardSummaryDto>;

public class GetDashboardSummaryQueryHandler(IApplicationDbContext db) : IRequestHandler<GetDashboardSummaryQuery, DashboardSummaryDto>
{
    public async Task<DashboardSummaryDto> Handle(GetDashboardSummaryQuery r, CancellationToken ct)
    {
        var rooms = await db.Rooms.AsNoTracking().Select(x => new { x.Building!.Name, x.CurrentOccupancy, x.MaxCapacity }).ToListAsync(ct);
        var bills = await db.UtilityBills.AsNoTracking().Select(b => new { b.BillingMonth, b.TotalAmount, b.PaidAmount }).ToListAsync(ct);
        var late = await db.GateAccessLogs.AsNoTracking().Where(l => l.IsLateCurfew)
            .Select(l => new { l.GatePassQr!.Contract!.Student!.StudentCode, l.GatePassQr.Contract.Student.FullName }).ToListAsync(ct);
        return new(
            rooms.GroupBy(x => x.Name).Select(g => new OccupancyDto(g.Key, g.Sum(x => x.CurrentOccupancy), g.Sum(x => x.MaxCapacity)))
                .OrderBy(x => x.Building).ToList(),
            bills.GroupBy(b => b.BillingMonth).OrderByDescending(g => g.Key).Take(6)
                .Select(g => new MonthlyMoneyDto(g.Key, g.Sum(b => b.PaidAmount), g.Sum(b => b.TotalAmount - b.PaidAmount))).ToList(),
            late.GroupBy(x => x).Select(g => new LateStudentDto(g.Key.StudentCode, g.Key.FullName, g.Count()))
                .OrderByDescending(x => x.Count).Take(5).ToList());
    }
}
