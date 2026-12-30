namespace DormHub.Application.Features.Utilities.Commands;

public record RecordMeterReadingCommand(Guid RoomId, string BillingMonth, int? ElectricOld, int ElectricNew, int? WaterOld, int WaterNew) : ICommand<Guid>;

public class RecordMeterReadingCommandValidator : AbstractValidator<RecordMeterReadingCommand>
{
    public RecordMeterReadingCommandValidator()
    {
        RuleFor(x => x.RoomId).NotEmpty();
        RuleFor(x => x.BillingMonth).Matches(@"^\d{4}-(0[1-9]|1[0-2])$");
        RuleFor(x => x.ElectricNew).GreaterThanOrEqualTo(0);
        RuleFor(x => x.WaterNew).GreaterThanOrEqualTo(0);
    }
}

public class RecordMeterReadingCommandHandler(IApplicationDbContext db) : IRequestHandler<RecordMeterReadingCommand, Guid>
{
    public async Task<Guid> Handle(RecordMeterReadingCommand r, CancellationToken ct)
    {
        if (!await db.Rooms.AnyAsync(x => x.Id == r.RoomId, ct)) throw new NotFoundException("Room");
        var last = await db.MeterReadings.Where(m => m.RoomId == r.RoomId).OrderByDescending(m => m.BillingMonth).FirstOrDefaultAsync(ct);
        if (last is not null && string.CompareOrdinal(r.BillingMonth, last.BillingMonth) <= 0)
            throw new DomainException("DUPLICATE_BILL_PERIOD", $"Readings exist up to {last.BillingMonth}.");
        var reading = new UtilityMeterReading
        {
            RoomId = r.RoomId, BillingMonth = r.BillingMonth,
            // Once a room has history, old indexes come from the server, never from the client.
            ElectricOld = last?.ElectricNew ?? r.ElectricOld ?? 0, ElectricNew = r.ElectricNew,
            WaterOld = last?.WaterNew ?? r.WaterOld ?? 0, WaterNew = r.WaterNew
        };
        reading.ValidateReadings();
        db.MeterReadings.Add(reading);
        await db.SaveChangesAsync(ct);
        return reading.Id;
    }
}
