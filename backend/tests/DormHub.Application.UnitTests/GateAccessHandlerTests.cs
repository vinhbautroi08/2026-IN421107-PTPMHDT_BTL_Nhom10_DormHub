using DormHub.Application.Common.Interfaces;
using DormHub.Application.Features.Contracts.Commands;
using DormHub.Application.Features.GatePasses.Commands;
using DormHub.Application.Features.GatePasses.Queries;
using DormHub.Domain.Common;
using DormHub.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
namespace DormHub.Application.UnitTests;

public class GateAccessHandlerTests
{
    private static async Task<DomainException> FailWith(Func<Task> act) =>
        (await FluentActions.Invoking(act).Should().ThrowAsync<DomainException>()).Which;

    /// <summary>A guard is signed in; returns the QR token of the seeded student.</summary>
    private static async Task<(TestHost Host, string Token)> SetupAsync()
    {
        var host = await TestHost.CreateAsync(RoleType.Guard);
        host.CurrentUser.Id = (await host.Db.Users.SingleAsync(u => u.Username == "guard")).Id;
        var token = (await host.Db.GatePassQrs.SingleAsync()).Token;
        return (host, token);
    }

    private static Task<ScanResult> Scan(TestHost host, string token, GateDirection direction = GateDirection.In) =>
        host.Sender.Send(new ScanGatePassQrCommand(token, direction));

    /// <summary>Moves the fake clock to the given Vietnam time, tomorrow.</summary>
    private static void MoveToLocalTime(TestHost host, int hour, int minute)
    {
        var local = VietnamTime.ToLocal(host.Clock.GetUtcNow().UtcDateTime);
        host.Clock.Advance(local.Date.AddDays(1).AddHours(hour).AddMinutes(minute) - local);
    }

    [Fact]
    public async Task Scan_WithValidQr_ReturnsStudentAndWritesLog()
    {
        var (host, token) = await SetupAsync();

        var result = await Scan(host, token);

        result.StudentCode.Should().Be("SV0001");
        result.RoomName.Should().Be("A-101");
        var log = await host.Db.GateAccessLogs.SingleAsync();
        log.GuardUserId.Should().Be(host.CurrentUser.Id!.Value);
        log.Direction.Should().Be(GateDirection.In);
    }

    [Fact]
    public async Task Scan_WithTamperedSignature_ThrowsInvalidSignature()
    {
        var (host, token) = await SetupAsync();
        var parts = token.Split('.');

        var ex = await FailWith(() => Scan(host, $"{parts[0]}.{new string('A', parts[1].Length)}"));

        ex.ErrorCode.Should().Be("QR_INVALID_SIGNATURE");
        ex.Status.Should().Be(403);
        (await host.Db.GateAccessLogs.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Scan_WithTextThatIsNotAToken_ThrowsInvalidSignature()
    {
        var (host, _) = await SetupAsync();
        (await FailWith(() => Scan(host, "hello"))).ErrorCode.Should().Be("QR_INVALID_SIGNATURE");
    }

    [Fact]
    public async Task Scan_WithGenuineSignatureButUnknownPass_ThrowsNotFound()
    {
        var (host, _) = await SetupAsync();
        var (payload, signature) = host.Services.GetRequiredService<IQrService>().Sign(Guid.NewGuid());
        (await FailWith(() => Scan(host, $"{payload}.{signature}"))).Status.Should().Be(404);
    }

    [Fact]
    public async Task Scan_WithEmptyToken_FailsValidation()
    {
        var (host, _) = await SetupAsync();
        await FluentActions.Invoking(() => Scan(host, "")).Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task Scan_AfterContractTerminated_ThrowsRevoked()
    {
        var (host, token) = await SetupAsync();
        var contract = await host.Db.Contracts.SingleAsync();
        await host.Sender.Send(new TerminateContractCommand(contract.Id, "Moved out", false));

        var ex = await FailWith(() => Scan(host, token));

        ex.ErrorCode.Should().Be("QR_EXPIRED_OR_REVOKED");
        ex.Status.Should().Be(403);
    }

    [Fact]
    public async Task Scan_AfterTransfer_RejectsOldQrAndAcceptsNewOne()
    {
        var (host, oldToken) = await SetupAsync();
        var contract = await host.Db.Contracts.SingleAsync();
        var target = await host.Db.Rooms.SingleAsync(r => r.RoomNumber == "204");
        await host.Sender.Send(new TransferRoomCommand(contract.Id, target.Id));
        var newToken = (await host.Db.GatePassQrs.SingleAsync(p => !p.IsRevoked)).Token;

        (await FailWith(() => Scan(host, oldToken))).ErrorCode.Should().Be("QR_EXPIRED_OR_REVOKED");
        (await Scan(host, newToken)).RoomName.Should().Be("A-204");
    }

    [Fact]
    public async Task Scan_AfterTheContractEndDate_ThrowsExpired()
    {
        var (host, token) = await SetupAsync();
        host.Clock.Advance(TimeSpan.FromDays(200)); // the seeded contract lasts about 5 more months

        (await FailWith(() => Scan(host, token))).ErrorCode.Should().Be("QR_EXPIRED_OR_REVOKED");
    }

    [Fact]
    public async Task Scan_SameDirectionWithin60Seconds_ThrowsPassback_ThenAllowedAt60()
    {
        var (host, token) = await SetupAsync();
        await Scan(host, token);
        host.Clock.Advance(TimeSpan.FromSeconds(59));

        var ex = await FailWith(() => Scan(host, token));
        ex.ErrorCode.Should().Be("QR_PASSBACK_VIOLATION");
        ex.Status.Should().Be(429);

        host.Clock.Advance(TimeSpan.FromSeconds(1));
        await Scan(host, token);
        (await host.Db.GateAccessLogs.CountAsync()).Should().Be(2);
    }

    [Fact]
    public async Task Scan_OppositeDirectionImmediately_IsAllowed()
    {
        var (host, token) = await SetupAsync();
        await Scan(host, token, GateDirection.In);
        await Scan(host, token, GateDirection.Out);
        (await host.Db.GateAccessLogs.CountAsync()).Should().Be(2);
    }

    [Theory]
    [InlineData(22, 29, GateDirection.In, false)]
    [InlineData(22, 30, GateDirection.In, false)] // exactly at curfew is on time
    [InlineData(22, 31, GateDirection.In, true)]
    [InlineData(4, 59, GateDirection.In, true)]
    [InlineData(5, 0, GateDirection.In, false)]
    [InlineData(23, 0, GateDirection.Out, false)] // leaving is never "late"
    public async Task Scan_FlagsLateCurfewByVietnamTime(int hour, int minute, GateDirection direction, bool late)
    {
        var (host, token) = await SetupAsync();
        MoveToLocalTime(host, hour, minute);

        var result = await Scan(host, token, direction);

        result.IsLateCurfew.Should().Be(late);
        (await host.Db.GateAccessLogs.SingleAsync()).IsLateCurfew.Should().Be(late);
    }

    [Fact]
    public async Task Regenerate_ByStudent_RevokesTheOldQr()
    {
        var (host, oldToken) = await SetupAsync();
        var guardId = host.CurrentUser.Id;
        host.CurrentUser.Role = RoleType.Student;
        host.CurrentUser.Id = (await host.Db.Users.SingleAsync(u => u.Username == "student")).Id;

        await host.Sender.Send(new RegenerateGatePassQrCommand());

        var newToken = (await host.Db.GatePassQrs.SingleAsync(p => !p.IsRevoked)).Token;
        newToken.Should().NotBe(oldToken);
        host.CurrentUser.Role = RoleType.Guard;
        host.CurrentUser.Id = guardId;
        (await FailWith(() => Scan(host, oldToken))).ErrorCode.Should().Be("QR_EXPIRED_OR_REVOKED");
        await Scan(host, newToken);
    }

    [Fact]
    public async Task GateLogs_ForAStudent_ContainOnlyTheirOwnEntries()
    {
        var (host, token) = await SetupAsync();
        await Scan(host, token);
        var owner = await host.Db.Users.SingleAsync(u => u.Username == "student");
        var other = await host.Db.Users.SingleAsync(u => u.Username == "SV0002");
        host.CurrentUser.Role = RoleType.Student;

        host.CurrentUser.Id = owner.Id;
        (await host.Sender.Send(new GetGateAccessLogsQuery())).Total.Should().Be(1);
        host.CurrentUser.Id = other.Id;
        (await host.Sender.Send(new GetGateAccessLogsQuery())).Total.Should().Be(0);
    }
}
