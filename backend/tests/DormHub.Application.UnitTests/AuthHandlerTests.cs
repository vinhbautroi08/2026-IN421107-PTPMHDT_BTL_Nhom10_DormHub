using DormHub.Application.Features.Auth.Commands;
using DormHub.Domain.Common;
using DormHub.Domain.Enums;
using DormHub.Infrastructure.Persistence;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
namespace DormHub.Application.UnitTests;

public class AuthHandlerTests
{
    private static LoginCommand Login(string user = "student", string password = DbSeeder.DemoPassword) => new(user, password);

    private static async Task<DomainException> FailWith(Func<Task> act) =>
        (await FluentActions.Invoking(act).Should().ThrowAsync<DomainException>()).Which;

    [Fact]
    public async Task Login_WithValidCredentials_ReturnsTokensAndStoresOnlyTheHash()
    {
        var host = await TestHost.CreateAsync();
        var result = await host.Sender.Send(Login());

        result.User.Username.Should().Be("student");
        result.AccessToken.Should().NotBeNullOrEmpty();
        var stored = await host.Db.RefreshTokens.SingleAsync();
        stored.TokenHash.Should().NotBe(result.RefreshToken);
        stored.ExpiresAt.Should().BeCloseTo(host.Clock.GetUtcNow().UtcDateTime.AddDays(7), TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task Login_WithWrongPassword_ThrowsInvalidCredentials()
    {
        var host = await TestHost.CreateAsync();
        var ex = await FailWith(() => host.Sender.Send(Login(password: "wrong-password")));
        ex.ErrorCode.Should().Be("INVALID_CREDENTIALS");
        ex.Status.Should().Be(401);
    }

    [Fact]
    public async Task Login_WithUnknownUser_GivesTheSameErrorAsWrongPassword()
    {
        var host = await TestHost.CreateAsync();
        (await FailWith(() => host.Sender.Send(Login("nobody")))).ErrorCode.Should().Be("INVALID_CREDENTIALS");
    }

    [Fact]
    public async Task Login_WhenAccountIsLocked_ThrowsAccountLocked()
    {
        var host = await TestHost.CreateAsync();
        (await host.Db.Users.SingleAsync(u => u.Username == "student")).IsLocked = true;
        await host.Db.SaveChangesAsync();

        var ex = await FailWith(() => host.Sender.Send(Login()));
        ex.ErrorCode.Should().Be("ACCOUNT_LOCKED");
        ex.Status.Should().Be(403);
    }

    [Fact]
    public async Task Login_WithEmptyFields_FailsValidation()
    {
        var host = await TestHost.CreateAsync();
        await FluentActions.Invoking(() => host.Sender.Send(new LoginCommand("", ""))).Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task Refresh_RotatesTheToken_AndKeepsOneActiveTokenInTheFamily()
    {
        var host = await TestHost.CreateAsync();
        var first = await host.Sender.Send(Login());
        var second = await host.Sender.Send(new RefreshTokenCommand(first.RefreshToken));

        second.RefreshToken.Should().NotBe(first.RefreshToken);
        var tokens = await host.Db.RefreshTokens.ToListAsync();
        tokens.Should().HaveCount(2);
        tokens.Select(t => t.FamilyId).Distinct().Should().HaveCount(1);
        tokens.Count(t => t.RevokedAt is null).Should().Be(1);
    }

    [Fact]
    public async Task Refresh_WhenAnOldTokenIsReused_RevokesTheWholeFamily()
    {
        var host = await TestHost.CreateAsync();
        var first = await host.Sender.Send(Login());
        var second = await host.Sender.Send(new RefreshTokenCommand(first.RefreshToken));

        var ex = await FailWith(() => host.Sender.Send(new RefreshTokenCommand(first.RefreshToken)));
        ex.ErrorCode.Should().Be("TOKEN_REUSE_DETECTED");
        (await host.Db.RefreshTokens.ToListAsync()).Should().OnlyContain(t => t.RevokedAt != null);
        // the newest token was revoked too, so the attacker and the victim must both sign in again
        await FailWith(() => host.Sender.Send(new RefreshTokenCommand(second.RefreshToken)));
    }

    [Fact]
    public async Task Refresh_WithUnknownToken_ThrowsInvalidRefreshToken()
    {
        var host = await TestHost.CreateAsync();
        (await FailWith(() => host.Sender.Send(new RefreshTokenCommand("not-a-real-token")))).ErrorCode.Should().Be("INVALID_REFRESH_TOKEN");
    }

    [Fact]
    public async Task Refresh_AfterSevenDays_ThrowsInvalidRefreshToken()
    {
        var host = await TestHost.CreateAsync();
        var first = await host.Sender.Send(Login());
        host.Clock.Advance(TimeSpan.FromDays(8));
        (await FailWith(() => host.Sender.Send(new RefreshTokenCommand(first.RefreshToken)))).ErrorCode.Should().Be("INVALID_REFRESH_TOKEN");
    }

    [Fact]
    public async Task Refresh_WhenUserWasLockedMeanwhile_IsRejected()
    {
        var host = await TestHost.CreateAsync();
        var first = await host.Sender.Send(Login());
        (await host.Db.Users.SingleAsync(u => u.Username == "student")).IsLocked = true;
        await host.Db.SaveChangesAsync();
        (await FailWith(() => host.Sender.Send(new RefreshTokenCommand(first.RefreshToken)))).ErrorCode.Should().Be("INVALID_REFRESH_TOKEN");
    }

    [Fact]
    public async Task Logout_RevokesTheRefreshToken()
    {
        var host = await TestHost.CreateAsync();
        var first = await host.Sender.Send(Login());
        await host.Sender.Send(new LogoutCommand(first.RefreshToken));

        (await host.Db.RefreshTokens.SingleAsync()).RevokedAt.Should().NotBeNull();
        await FailWith(() => host.Sender.Send(new RefreshTokenCommand(first.RefreshToken)));
    }

    [Fact]
    public async Task ToggleUserLock_RevokesTokens_AndBlocksLogin_ThenUnlocks()
    {
        var host = await TestHost.CreateAsync();
        await host.Sender.Send(Login());
        var student = await host.Db.Users.SingleAsync(u => u.Username == "student");

        (await host.Sender.Send(new ToggleUserLockCommand(student.Id))).Should().BeTrue();
        (await host.Db.RefreshTokens.ToListAsync()).Should().OnlyContain(t => t.RevokedAt != null);
        (await FailWith(() => host.Sender.Send(Login()))).ErrorCode.Should().Be("ACCOUNT_LOCKED");

        (await host.Sender.Send(new ToggleUserLockCommand(student.Id))).Should().BeFalse();
        (await host.Sender.Send(Login())).User.Username.Should().Be("student");
    }

    [Fact]
    public async Task ToggleUserLock_OnYourOwnAccount_IsRejected()
    {
        var host = await TestHost.CreateAsync();
        var admin = await host.Db.Users.SingleAsync(u => u.Username == "admin");
        host.CurrentUser.Id = admin.Id;
        (await FailWith(() => host.Sender.Send(new ToggleUserLockCommand(admin.Id)))).ErrorCode.Should().Be("CANNOT_LOCK_SELF");
    }

    [Fact]
    public async Task CreateUser_StoresAHashedPassword_AndTheUserCanSignIn()
    {
        var host = await TestHost.CreateAsync();
        await host.Sender.Send(new CreateUserCommand("newguard", "Str0ng-Pass", "New Guard", RoleType.Guard));

        (await host.Db.Users.SingleAsync(u => u.Username == "newguard")).PasswordHash.Should().NotBe("Str0ng-Pass");
        (await host.Sender.Send(Login("newguard", "Str0ng-Pass"))).User.Role.Should().Be(RoleType.Guard);
    }

    [Fact]
    public async Task CreateUser_WithExistingUsername_ThrowsDuplicateUsername()
    {
        var host = await TestHost.CreateAsync();
        var ex = await FailWith(() => host.Sender.Send(new CreateUserCommand("admin", "Str0ng-Pass", "Other", RoleType.Manager)));
        ex.ErrorCode.Should().Be("DUPLICATE_USERNAME");
        ex.Status.Should().Be(409);
    }

    [Theory]
    [InlineData("ab", "Str0ng-Pass", RoleType.Guard)]    // username too short
    [InlineData("okuser", "short", RoleType.Guard)]      // password too short
    [InlineData("okuser", "Str0ng-Pass", RoleType.Student)] // students are created from their profile
    public void CreateUserValidator_RejectsInvalidInput(string username, string password, RoleType role) =>
        new CreateUserCommandValidator().Validate(new CreateUserCommand(username, password, "Full Name", role)).IsValid.Should().BeFalse();
}
