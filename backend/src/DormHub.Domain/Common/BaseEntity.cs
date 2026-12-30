namespace DormHub.Domain.Common;

public interface IDomainEvent;

public abstract class BaseEntity
{
    private readonly List<IDomainEvent> _events = [];
    public Guid Id { get; init; } = Guid.NewGuid();
    public IReadOnlyList<IDomainEvent> DomainEvents => _events;
    protected void Raise(IDomainEvent e) => _events.Add(e);
    public void ClearDomainEvents() => _events.Clear();
}

/// <summary>Vietnam time (UTC+7, no daylight saving).</summary>
public static class VietnamTime
{
    public static readonly TimeSpan Offset = TimeSpan.FromHours(7);
    public static DateTime ToLocal(DateTime utc) => utc + Offset;
    public static DateOnly Today(DateTime utc) => DateOnly.FromDateTime(ToLocal(utc));
    public static DateTime EndOfDayUtc(DateOnly date) =>
        DateTime.SpecifyKind(date.ToDateTime(new TimeOnly(23, 59, 59)) - Offset, DateTimeKind.Utc);
}
