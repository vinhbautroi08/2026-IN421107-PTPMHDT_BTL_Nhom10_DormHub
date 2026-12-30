using DormHub.Application.Common.Interfaces;
using DormHub.Application.Features.Contracts.Commands;
using DormHub.Domain.Common;
using DormHub.Domain.Enums;
using DormHub.Infrastructure;
using DormHub.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
namespace DormHub.Application.UnitTests;

public class ContractHandlerTests
{
    /// <summary>Real MediatR pipeline over an in-memory database.</summary>
    private static async Task<(IServiceProvider, DormHubDbContext)> SetupAsync()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        { ["Qr:Secret"] = new string('q', 40), ["Jwt:Secret"] = new string('j', 40) }).Build();
        var user = new Mock<ICurrentUser>();
        user.SetupGet(u => u.Role).Returns(RoleType.Admin);
        var services = new ServiceCollection().AddLogging().AddSingleton<IConfiguration>(config);
        services.AddApplication().AddInfrastructure(config);
        var name = Guid.NewGuid().ToString();
        services.AddSingleton(user.Object);
        services.AddScoped<IApplicationDbContext>(p => p.GetRequiredService<DormHubDbContext>());
        var options = new DbContextOptionsBuilder<DormHubDbContext>().UseInMemoryDatabase(name)
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)).Options;
        services.AddScoped(p => new DormHubDbContext(options, p.GetRequiredService<IPublisher>()));
        var scope = services.BuildServiceProvider().CreateScope().ServiceProvider;
        var db = scope.GetRequiredService<DormHubDbContext>();
        await DbSeeder.SeedAsync(db, scope.GetRequiredService<IPasswordHasher>(), DateTime.UtcNow);
        return (scope, db);
    }

    private static CreateContractCommand Command(Guid student, Guid room) =>
        new(student, room, DateOnly.FromDateTime(DateTime.UtcNow), DateOnly.FromDateTime(DateTime.UtcNow).AddMonths(6), 0);

    [Fact]
    public async Task Handle_WhenRoomIsFull_ThrowsRoomCapacityExceededException()
    {
        var (sp, db) = await SetupAsync();
        var student = await db.Students.SingleAsync(s => s.StudentCode == "SV0002");
        var full = await db.Rooms.SingleAsync(r => r.Status == RoomStatus.Full);
        await FluentActions.Invoking(() => sp.GetRequiredService<ISender>().Send(Command(student.Id, full.Id)))
            .Should().ThrowAsync<RoomCapacityExceededException>();
    }

    [Fact]
    public async Task Handle_WhenStudentHasActiveContract_Throws()
    {
        var (sp, db) = await SetupAsync();
        var student = await db.Students.SingleAsync(s => s.StudentCode == "SV0001");
        var room = await db.Rooms.SingleAsync(r => r.RoomNumber == "204");
        (await FluentActions.Invoking(() => sp.GetRequiredService<ISender>().Send(Command(student.Id, room.Id)))
            .Should().ThrowAsync<DomainException>()).Which.ErrorCode.Should().Be("STUDENT_ALREADY_HAS_ACTIVE_CONTRACT");
    }

    [Fact]
    public async Task Handle_WhenTransferred_RevokesOldQrAndIssuesNewOne()
    {
        var (sp, db) = await SetupAsync();
        var contract = await db.Contracts.SingleAsync();
        var target = await db.Rooms.SingleAsync(r => r.RoomNumber == "204");
        await sp.GetRequiredService<ISender>().Send(new TransferRoomCommand(contract.Id, target.Id));
        var passes = await db.GatePassQrs.ToListAsync();
        passes.Should().HaveCount(2);
        passes.Count(p => p.IsRevoked).Should().Be(1);
        (await db.AuditLogs.SingleAsync()).Action.Should().Be(nameof(TransferRoomCommand));
    }

    [Fact]
    public async Task Handle_WhenTerminated_RevokesQrAndFreesRoom()
    {
        var (sp, db) = await SetupAsync();
        var contract = await db.Contracts.SingleAsync();
        await sp.GetRequiredService<ISender>().Send(new TerminateContractCommand(contract.Id, "Moved out", false));
        (await db.GatePassQrs.SingleAsync()).IsRevoked.Should().BeTrue();
        (await db.Rooms.SingleAsync(r => r.Id == contract.RoomId)).CurrentOccupancy.Should().Be(0);
    }
}
