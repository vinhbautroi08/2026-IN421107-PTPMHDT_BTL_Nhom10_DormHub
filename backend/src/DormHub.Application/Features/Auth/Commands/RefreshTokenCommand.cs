namespace DormHub.Application.Features.Auth.Commands;

public record RefreshTokenCommand(string RefreshToken) : ICommand<AuthResult>;

public class RefreshTokenCommandValidator : AbstractValidator<RefreshTokenCommand>
{
    public RefreshTokenCommandValidator() => RuleFor(x => x.RefreshToken).NotEmpty();
}

public class RefreshTokenCommandHandler(IApplicationDbContext db, ITokenService tokens, TimeProvider clock)
    : IRequestHandler<RefreshTokenCommand, AuthResult>
{
    public async Task<AuthResult> Handle(RefreshTokenCommand r, CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var hash = tokens.HashToken(r.RefreshToken);
        var stored = await db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, ct)
            ?? throw new DomainException("INVALID_REFRESH_TOKEN", "Please sign in again.", 401);

        if (stored.RevokedAt is not null) // reuse detected: revoke the whole family
        {
            var family = await db.RefreshTokens.Where(t => t.FamilyId == stored.FamilyId).ToListAsync(ct);
            family.ForEach(t => t.Revoke(now));
            await db.SaveChangesAsync(ct);
            throw new DomainException("TOKEN_REUSE_DETECTED", "This session was revoked. Please sign in again.", 401);
        }
        var user = await db.Users.FirstAsync(u => u.Id == stored.UserId, ct);
        if (stored.ExpiresAt <= now || user.IsLocked)
            throw new DomainException("INVALID_REFRESH_TOKEN", "Please sign in again.", 401);

        stored.Revoke(now);
        var result = AuthIssuer.Issue(db, tokens, user, stored.FamilyId, now);
        await db.SaveChangesAsync(ct);
        return result;
    }
}
