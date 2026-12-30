namespace DormHub.Application.Features.Utilities.Queries;

public record ReadingDto(Guid Id, Guid RoomId, string RoomName, string BillingMonth, int ElectricOld, int ElectricNew, int WaterOld, int WaterNew);
public record ShareDto(Guid StudentId, string StudentName, int Days, decimal Amount, decimal PaidAmount);
public record BillDto(Guid Id, string RoomName, string BillingMonth, decimal ElectricAmount, decimal WaterAmount, decimal PenaltyAmount,
    decimal TotalAmount, decimal PaidAmount, DateOnly DueDate, BillStatus Status, List<ShareDto> Shares);

public record GetTariffRatesQuery : IQuery<List<TariffRate>>;
public class GetTariffRatesQueryHandler(IApplicationDbContext db) : IRequestHandler<GetTariffRatesQuery, List<TariffRate>>
{
    public Task<List<TariffRate>> Handle(GetTariffRatesQuery r, CancellationToken ct) =>
        db.TariffRates.AsNoTracking().OrderByDescending(t => t.EffectiveFrom).ThenBy(t => t.Type).ThenBy(t => t.TierOrder).ToListAsync(ct);
}

public record GetMeterReadingsQuery(string? BillingMonth = null, int Page = 1, int PageSize = 10) : IQuery<PagedResult<ReadingDto>>;
public class GetMeterReadingsQueryHandler(IApplicationDbContext db) : IRequestHandler<GetMeterReadingsQuery, PagedResult<ReadingDto>>
{
    public Task<PagedResult<ReadingDto>> Handle(GetMeterReadingsQuery r, CancellationToken ct) =>
        db.MeterReadings.AsNoTracking().Where(m => r.BillingMonth == null || m.BillingMonth == r.BillingMonth)
            .OrderByDescending(m => m.BillingMonth).ThenBy(m => m.Room!.RoomNumber)
            .Select(m => new ReadingDto(m.Id, m.RoomId, m.Room!.Building!.Code + "-" + m.Room.RoomNumber, m.BillingMonth,
                m.ElectricOld, m.ElectricNew, m.WaterOld, m.WaterNew))
            .ToPagedAsync(r.Page, r.PageSize, ct);
}

internal static class BillProjection
{
    public static IQueryable<BillDto> ToDto(this IQueryable<UtilityBill> q, Guid? onlyUserId = null) => q.Select(b => new BillDto(
        b.Id, b.Room!.Building!.Code + "-" + b.Room.RoomNumber, b.BillingMonth, b.ElectricAmount, b.WaterAmount, b.PenaltyAmount,
        b.TotalAmount, b.PaidAmount, b.DueDate, b.Status,
        b.Shares.Where(s => onlyUserId == null || s.Student!.UserId == onlyUserId)
            .Select(s => new ShareDto(s.StudentId, s.Student!.FullName, s.Days, s.Amount, s.PaidAmount)).ToList()));
}

public record GetUtilityBillsQuery(BillStatus? Status = null, int Page = 1, int PageSize = 10) : IQuery<PagedResult<BillDto>>;
public class GetUtilityBillsQueryHandler(IApplicationDbContext db) : IRequestHandler<GetUtilityBillsQuery, PagedResult<BillDto>>
{
    public Task<PagedResult<BillDto>> Handle(GetUtilityBillsQuery r, CancellationToken ct) =>
        db.UtilityBills.AsNoTracking().Where(b => r.Status == null || b.Status == r.Status)
            .OrderByDescending(b => b.BillingMonth).ThenBy(b => b.Room!.RoomNumber).ToDto().ToPagedAsync(r.Page, r.PageSize, ct);
}

public record GetMyUtilityBillsQuery(int Page = 1, int PageSize = 10) : IQuery<PagedResult<BillDto>>;
public class GetMyUtilityBillsQueryHandler(IApplicationDbContext db, ICurrentUser me) : IRequestHandler<GetMyUtilityBillsQuery, PagedResult<BillDto>>
{
    public Task<PagedResult<BillDto>> Handle(GetMyUtilityBillsQuery r, CancellationToken ct) =>
        db.UtilityBills.AsNoTracking().Where(b => b.Shares.Any(s => s.Student!.UserId == me.Id))
            .OrderByDescending(b => b.BillingMonth).ToDto(me.Id).ToPagedAsync(r.Page, r.PageSize, ct);
}

public record PdfFile(byte[] Content, string FileName);
public record GetBillReceiptPdfQuery(Guid BillId) : IQuery<PdfFile>;
public class GetBillReceiptPdfQueryHandler(IApplicationDbContext db, ICurrentUser me, IReceiptPdfGenerator pdf)
    : IRequestHandler<GetBillReceiptPdfQuery, PdfFile>
{
    public async Task<PdfFile> Handle(GetBillReceiptPdfQuery r, CancellationToken ct)
    {
        var bill = await db.UtilityBills.AsNoTracking()
            .Include(b => b.Room!).ThenInclude(x => x.Building).Include(b => b.Reading)
            .Include(b => b.Shares).ThenInclude(s => s.Student).Include(b => b.Payments)
            .FirstOrDefaultAsync(b => b.Id == r.BillId, ct) ?? throw new NotFoundException("Bill");
        Guid? studentId = null;
        if (me.Role == RoleType.Student) // students only see their own share
            studentId = bill.Shares.FirstOrDefault(s => s.Student!.UserId == me.Id)?.StudentId ?? throw new NotFoundException("Bill");
        return new(pdf.Generate(bill, studentId), $"receipt-{bill.BillingMonth}-{bill.Room!.RoomNumber}.pdf");
    }
}
