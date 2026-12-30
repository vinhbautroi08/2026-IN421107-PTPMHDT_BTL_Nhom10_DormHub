namespace DormHub.Application.Features.Auth.Commands;

public record AuthUserDto(Guid Id, string Username, string FullName, RoleType Role);
public record AuthResult(string AccessToken, string RefreshToken, AuthUserDto User);
public record LoginCommand(string Username, string Password) : ICommand<AuthResult>;

public class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator() { RuleFor(x => x.Username).NotEmpty(); RuleFor(x => x.Password).NotEmpty(); }
}

public class LoginCommandHandler(IApplicationDbContext db, IPasswordHasher hasher, ITokenService tokens, TimeProvider clock)
    : IRequestHandler<LoginCommand, AuthResult>
{
    public async Task<AuthResult> Handle(LoginCommand r, CancellationToken ct)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Username == r.Username, ct);
        if (user is null || !hasher.Verify(r.Password, user.PasswordHash))
            throw new DomainException("INVALID_CREDENTIALS", "Wrong username or password.", 401);
        if (user.IsLocked) throw new DomainException("ACCOUNT_LOCKED", "This account is locked.", 403);
        var result = AuthIssuer.Issue(db, tokens, user, Guid.NewGuid(), clock.GetUtcNow().UtcDateTime);
        await db.SaveChangesAsync(ct);
        return result;
    }
}

internal static class AuthIssuer
{
    public static AuthResult Issue(IApplicationDbContext db, ITokenService tokens, User user, Guid family, DateTime now)
    {
        var (token, hash) = tokens.CreateRefreshToken();
        db.RefreshTokens.Add(new RefreshToken { UserId = user.Id, TokenHash = hash, FamilyId = family, ExpiresAt = now.AddDays(7) });
        return new(tokens.CreateAccessToken(user), token, new(user.Id, user.Username, user.FullName, user.Role));
    }
}
