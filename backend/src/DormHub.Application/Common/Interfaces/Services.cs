using Microsoft.EntityFrameworkCore.Storage;
namespace DormHub.Application.Common.Interfaces;

public interface IApplicationDbContext
{
    DbSet<User> Users { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<AuditLog> AuditLogs { get; }
    DbSet<Building> Buildings { get; }
    DbSet<Room> Rooms { get; }
    DbSet<Student> Students { get; }
    DbSet<Contract> Contracts { get; }
    DbSet<RoomStay> RoomStays { get; }
    DbSet<TariffRate> TariffRates { get; }
    DbSet<UtilityMeterReading> MeterReadings { get; }
    DbSet<UtilityBill> UtilityBills { get; }
    DbSet<GatePassQr> GatePassQrs { get; }
    DbSet<GateAccessLog> GateAccessLogs { get; }
    Task<int> SaveChangesAsync(CancellationToken ct = default);
    Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken ct = default);
}

public interface ICurrentUser { Guid? Id { get; } string? Username { get; } RoleType? Role { get; } }
public interface IPasswordHasher { string Hash(string password); bool Verify(string password, string hash); }
public interface ITokenService
{
    string CreateAccessToken(User user);
    (string Token, string Hash) CreateRefreshToken();
    string HashToken(string token);
}
public interface IQrService
{
    (string Payload, string Signature) Sign(Guid contractId);
    bool Verify(string payload, string signature);
    string RenderPngBase64(string content);
}
public interface IReceiptPdfGenerator { byte[] Generate(UtilityBill bill, Guid? studentId); }
