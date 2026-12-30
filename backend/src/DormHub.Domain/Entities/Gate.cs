using DormHub.Domain.Common;
using DormHub.Domain.Enums;
namespace DormHub.Domain.Entities;

public class GatePassQr : BaseEntity
{
    public Guid ContractId { get; init; }
    public Contract? Contract { get; set; }
    public required string TokenPayload { get; init; }
    public required string SignatureHash { get; init; }
    public DateTime ExpiresAt { get; private set; }
    public bool IsRevoked { get; private set; }
    public string Token => $"{TokenPayload}.{SignatureHash}";

    public bool IsValid(DateTime now) => !IsRevoked && now <= ExpiresAt;
    public void Revoke() => IsRevoked = true;
    public void SyncExpiry(DateOnly endDate) => ExpiresAt = VietnamTime.EndOfDayUtc(endDate);

    /// <summary>BR-03.</summary>
    public void EnsureValid(DateTime now)
    {
        if (!IsValid(now)) throw new DomainException("QR_EXPIRED_OR_REVOKED", "This gate pass is expired or revoked.", 403);
    }
}

public class GateAccessLog : BaseEntity
{
    public static readonly TimeSpan PassbackWindow = TimeSpan.FromSeconds(60);

    public Guid GatePassQrId { get; init; }
    public GatePassQr? GatePassQr { get; set; }
    public Guid GuardUserId { get; init; }
    public GateDirection Direction { get; init; }
    public DateTime ScannedAt { get; init; }
    public bool IsLateCurfew { get; init; }

    /// <summary>BR-07.</summary>
    public static void EnsureNoPassback(DateTime? lastSameDirection, DateTime now)
    {
        if (lastSameDirection is { } last && now - last < PassbackWindow)
            throw new DomainException("QR_PASSBACK_VIOLATION", "Same QR, same direction within 60 seconds.", 429);
    }

    /// <summary>Late: entering after curfew and before 05:00 local time.</summary>
    public static bool IsLate(GateDirection direction, DateTime nowUtc, TimeOnly curfew)
    {
        var local = TimeOnly.FromDateTime(VietnamTime.ToLocal(nowUtc));
        return direction == GateDirection.In && (local > curfew || local < new TimeOnly(5, 0));
    }
}
