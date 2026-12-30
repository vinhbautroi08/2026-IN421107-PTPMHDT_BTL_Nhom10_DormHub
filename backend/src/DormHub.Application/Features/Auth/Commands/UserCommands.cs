namespace DormHub.Application.Features.Auth.Commands;

public record LogoutCommand(string RefreshToken) : ICommand<bool>;
public class LogoutCommandHandler(IApplicationDbContext db, ITokenService tokens, TimeProvider clock) : IRequestHandler<LogoutCommand, bool>
{
    public async Task<bool> Handle(LogoutCommand r, CancellationToken ct)
    {
        var hash = tokens.HashToken(r.RefreshToken);
        var token = await db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, ct);
        token?.Revoke(clock.GetUtcNow().UtcDateTime);
        await db.SaveChangesAsync(ct);
        return true;
    }
}

public record CreateUserCommand(string Username, string Password, string FullName, RoleType Role) : ICommand<Guid>;
public class CreateUserCommandValidator : AbstractValidator<CreateUserCommand>
{
    public CreateUserCommandValidator()
    {
        RuleFor(x => x.Username).NotEmpty().Length(3, 50);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8);
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Role).IsInEnum().NotEqual(RoleType.Student).WithMessage("Create student accounts from the student profile.");
    }
}
public class CreateUserCommandHandler(IApplicationDbContext db, IPasswordHasher hasher) : IRequestHandler<CreateUserCommand, Guid>
{
    public async Task<Guid> Handle(CreateUserCommand r, CancellationToken ct)
    {
        if (await db.Users.AnyAsync(u => u.Username == r.Username, ct))
            throw new DomainException("DUPLICATE_USERNAME", "Username already exists.", 409);
        var user = new User { Username = r.Username, PasswordHash = hasher.Hash(r.Password), FullName = r.FullName, Role = r.Role };
        db.Users.Add(user);
        await db.SaveChangesAsync(ct);
        return user.Id;
    }
}

public record ToggleUserLockCommand(Guid UserId) : ICommand<bool>;
public class ToggleUserLockCommandHandler(IApplicationDbContext db, ICurrentUser current, TimeProvider clock) : IRequestHandler<ToggleUserLockCommand, bool>
{
    public async Task<bool> Handle(ToggleUserLockCommand r, CancellationToken ct)
    {
        if (r.UserId == current.Id) throw new DomainException("CANNOT_LOCK_SELF", "You cannot lock your own account.");
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == r.UserId, ct) ?? throw new NotFoundException("User");
        user.IsLocked = !user.IsLocked;
        if (user.IsLocked)
            foreach (var t in await db.RefreshTokens.Where(t => t.UserId == user.Id).ToListAsync(ct))
                t.Revoke(clock.GetUtcNow().UtcDateTime);
        await db.SaveChangesAsync(ct);
        return user.IsLocked;
    }
}
