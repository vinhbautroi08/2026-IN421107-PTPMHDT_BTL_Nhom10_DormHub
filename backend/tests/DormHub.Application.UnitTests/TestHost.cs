using DormHub.Application.Common.Interfaces;
using DormHub.Domain.Enums;
using DormHub.Infrastructure;
using DormHub.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
namespace DormHub.Application.UnitTests;

/// <summary>Clock the test can move forward (token expiry, curfew...).</summary>
public sealed class FakeClock(DateTimeOffset start) : TimeProvider
{
    private DateTimeOffset _now = start;
    public override DateTimeOffset GetUtcNow() => _now;
    public void Advance(TimeSpan by) => _now += by;
}

public sealed class TestUser : ICurrentUser
{
    public Guid? Id { get; set; }
    public string? Username { get; set; } = "tester";
    public RoleType? Role { get; set; } = RoleType.Admin;
}

/// <summary>Real MediatR pipeline over an in-memory database, seeded with the demo data.</summary>
public sealed class TestHost
{
    public required IServiceProvider Services { get; init; }
    public required DormHubDbContext Db { get; init; }
    public required FakeClock Clock { get; init; }
    public required TestUser CurrentUser { get; init; }
    public ISender Sender => Services.GetRequiredService<ISender>();

    public static async Task<TestHost> CreateAsync(RoleType role = RoleType.Admin)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        { ["Qr:Secret"] = new string('q', 40), ["Jwt:Secret"] = new string('j', 40) }).Build();
        var clock = new FakeClock(DateTimeOffset.UtcNow);
        var user = new TestUser { Role = role };

        var services = new ServiceCollection().AddLogging().AddSingleton<IConfiguration>(config);
        services.AddApplication().AddInfrastructure(config);
        services.AddSingleton<TimeProvider>(clock); // replaces TimeProvider.System
        services.AddSingleton<ICurrentUser>(user);
        var options = new DbContextOptionsBuilder<DormHubDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)).Options;
        services.AddScoped(p => new DormHubDbContext(options, p.GetRequiredService<IPublisher>()));
        services.AddScoped<IApplicationDbContext>(p => p.GetRequiredService<DormHubDbContext>());

        var scope = services.BuildServiceProvider().CreateScope().ServiceProvider;
        var db = scope.GetRequiredService<DormHubDbContext>();
        await DbSeeder.SeedAsync(db, scope.GetRequiredService<IPasswordHasher>(), clock.GetUtcNow().UtcDateTime);
        return new TestHost { Services = scope, Db = db, Clock = clock, CurrentUser = user };
    }
}
