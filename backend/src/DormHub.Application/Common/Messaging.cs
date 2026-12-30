namespace DormHub.Application.Common;

public interface ICommand<T> : IRequest<T>;
public interface IQuery<T> : IRequest<T>;
/// <summary>Commands written to the audit log.</summary>
public interface IAuditableCommand { Guid? EntityId { get; } }
public record DomainEventNotification<T>(T Event) : INotification where T : IDomainEvent;
public record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);

public static class Paging
{
    public static async Task<PagedResult<T>> ToPagedAsync<T>(this IQueryable<T> query, int page, int size, CancellationToken ct)
    {
        page = Math.Max(page, 1);
        size = size <= 0 ? 10 : Math.Min(size, 100);
        var total = await query.CountAsync(ct);
        var items = await query.Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return new(items, total, page, size);
    }
}
