using DormHub.Domain.Common;
using DormHub.Domain.Enums;
namespace DormHub.Domain.Entities;

public class User : BaseEntity
{
    public required string Username { get; set; }
    public required string PasswordHash { get; set; }
    public required string FullName { get; set; }
    public RoleType Role { get; set; }
    public bool IsLocked { get; set; }
}

public class RefreshToken : BaseEntity
{
    public Guid UserId { get; init; }
    public required string TokenHash { get; init; }
    public Guid FamilyId { get; init; }
    public DateTime ExpiresAt { get; init; }
    public DateTime? RevokedAt { get; private set; }
    public void Revoke(DateTime now) => RevokedAt ??= now;
}

public class AuditLog : BaseEntity
{
    public Guid? UserId { get; init; }
    public string? Username { get; init; }
    public required string Action { get; init; }
    public Guid? EntityId { get; init; }
    public required string Data { get; init; }
    public DateTime CreatedAt { get; init; }
}
