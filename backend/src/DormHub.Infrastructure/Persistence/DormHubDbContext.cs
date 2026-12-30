using DormHub.Application.Common;
using DormHub.Application.Common.Interfaces;
using DormHub.Domain.Common;
using DormHub.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
namespace DormHub.Infrastructure.Persistence;

public class DormHubDbContext(DbContextOptions<DormHubDbContext> options, IPublisher publisher)
    : DbContext(options), IApplicationDbContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<Building> Buildings => Set<Building>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Contract> Contracts => Set<Contract>();
    public DbSet<RoomStay> RoomStays => Set<RoomStay>();
    public DbSet<TariffRate> TariffRates => Set<TariffRate>();
    public DbSet<UtilityMeterReading> MeterReadings => Set<UtilityMeterReading>();
    public DbSet<UtilityBill> UtilityBills => Set<UtilityBill>();
    public DbSet<GatePassQr> GatePassQrs => Set<GatePassQr>();
    public DbSet<GateAccessLog> GateAccessLogs => Set<GateAccessLog>();

    public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken ct = default) => Database.BeginTransactionAsync(ct);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(DormHubDbContext).Assembly);
        foreach (var type in modelBuilder.Model.GetEntityTypes().Select(t => t.ClrType).ToList())
        {
            modelBuilder.Entity(type).Ignore(nameof(BaseEntity.DomainEvents));
            modelBuilder.Entity(type).Property(nameof(BaseEntity.Id)).ValueGeneratedNever();
        }
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        builder.Properties<Enum>().HaveConversion<string>().HaveMaxLength(20);
        builder.Properties<decimal>().HavePrecision(14, 2);
    }

    public override async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        // Events are handled BEFORE saving, so the contract change and its QR change commit atomically.
        var entities = ChangeTracker.Entries<BaseEntity>().Select(e => e.Entity).Where(e => e.DomainEvents.Count > 0).ToList();
        var events = entities.SelectMany(e => e.DomainEvents).ToList();
        entities.ForEach(e => e.ClearDomainEvents());
        foreach (var e in events)
            await publisher.Publish(Activator.CreateInstance(typeof(DomainEventNotification<>).MakeGenericType(e.GetType()), e)!, ct);
        return await base.SaveChangesAsync(ct);
    }
}
