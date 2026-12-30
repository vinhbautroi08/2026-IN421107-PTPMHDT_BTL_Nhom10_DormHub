using System.Text.Json;
namespace DormHub.Application.Common.Behaviors;

/// <summary>Adds the audit row before the handler runs, so it is saved together with the business change (or not at all).</summary>
public class AuditLoggingBehavior<TRequest, TResponse>(IApplicationDbContext db, ICurrentUser user, TimeProvider clock)
    : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull
{
    public Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        if (request is IAuditableCommand audit)
            db.AuditLogs.Add(new AuditLog
            {
                UserId = user.Id, Username = user.Username, Action = typeof(TRequest).Name, EntityId = audit.EntityId,
                Data = JsonSerializer.Serialize(request, request.GetType()), CreatedAt = clock.GetUtcNow().UtcDateTime
            });
        return next();
    }
}
