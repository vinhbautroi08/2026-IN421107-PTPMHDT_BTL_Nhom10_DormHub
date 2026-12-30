using DormHub.Application.Features.Auth.Commands;
namespace DormHub.Application.Features.Auth.Queries;

public record GetCurrentUserQuery : IQuery<AuthUserDto>;
public class GetCurrentUserQueryHandler(IApplicationDbContext db, ICurrentUser me) : IRequestHandler<GetCurrentUserQuery, AuthUserDto>
{
    public async Task<AuthUserDto> Handle(GetCurrentUserQuery r, CancellationToken ct) =>
        await db.Users.AsNoTracking().Where(u => u.Id == me.Id)
            .Select(u => new AuthUserDto(u.Id, u.Username, u.FullName, u.Role)).FirstOrDefaultAsync(ct)
        ?? throw new NotFoundException("User");
}

public record UserDto(Guid Id, string Username, string FullName, RoleType Role, bool IsLocked);
public record GetUsersQuery(int Page = 1, int PageSize = 10) : IQuery<PagedResult<UserDto>>;
public class GetUsersQueryHandler(IApplicationDbContext db) : IRequestHandler<GetUsersQuery, PagedResult<UserDto>>
{
    public Task<PagedResult<UserDto>> Handle(GetUsersQuery r, CancellationToken ct) =>
        db.Users.AsNoTracking().OrderBy(u => u.Username)
            .Select(u => new UserDto(u.Id, u.Username, u.FullName, u.Role, u.IsLocked)).ToPagedAsync(r.Page, r.PageSize, ct);
}

public record GetAuditLogsQuery(int Page = 1, int PageSize = 20) : IQuery<PagedResult<AuditLog>>;
public class GetAuditLogsQueryHandler(IApplicationDbContext db) : IRequestHandler<GetAuditLogsQuery, PagedResult<AuditLog>>
{
    public Task<PagedResult<AuditLog>> Handle(GetAuditLogsQuery r, CancellationToken ct) =>
        db.AuditLogs.AsNoTracking().OrderByDescending(a => a.CreatedAt).ToPagedAsync(r.Page, r.PageSize, ct);
}
