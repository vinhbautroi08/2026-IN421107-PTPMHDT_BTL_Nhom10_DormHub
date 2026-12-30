using DormHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace DormHub.Infrastructure.Persistence.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b) { b.ToTable("users"); b.HasIndex(x => x.Username).IsUnique(); b.Property(x => x.Username).HasMaxLength(50); }
}
public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> b)
    {
        b.ToTable("refresh_tokens");
        b.HasIndex(x => x.TokenHash).IsUnique();
        b.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        b.Property(x => x.RevokedAt).IsConcurrencyToken(); // two parallel refreshes: only one wins
    }
}
public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> b) { b.ToTable("audit_logs"); b.HasIndex(x => x.CreatedAt); }
}
public class BuildingConfiguration : IEntityTypeConfiguration<Building>
{
    public void Configure(EntityTypeBuilder<Building> b) { b.ToTable("buildings"); b.HasIndex(x => x.Code).IsUnique(); }
}
public class RoomConfiguration : IEntityTypeConfiguration<Room>
{
    public void Configure(EntityTypeBuilder<Room> b)
    {
        b.ToTable("dorm_rooms");
        b.HasIndex(x => new { x.BuildingId, x.RoomNumber }).IsUnique();
        b.HasOne(x => x.Building).WithMany().HasForeignKey(x => x.BuildingId).OnDelete(DeleteBehavior.Restrict);
        b.Property(x => x.MaxCapacity);
        b.Property(x => x.CurrentOccupancy);
        b.Property(x => x.GenderType);
        b.Property(x => x.Version).IsRowVersion(); // PostgreSQL xmin
    }
}
public class StudentConfiguration : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> b)
    {
        b.ToTable("students");
        b.HasIndex(x => x.StudentCode).IsUnique();
        b.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.SetNull);
    }
}
public class ContractConfiguration : IEntityTypeConfiguration<Contract>
{
    public void Configure(EntityTypeBuilder<Contract> b)
    {
        b.ToTable("contracts");
        b.HasIndex(x => x.ContractCode).IsUnique();
        b.HasIndex(x => x.StudentId).IsUnique().HasFilter("status = 'Active'"); // BR-02
        b.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Room).WithMany().HasForeignKey(x => x.RoomId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(x => x.Stays).WithOne().HasForeignKey(x => x.ContractId);
        b.Property(x => x.StartDate);
        b.Property(x => x.EndDate);
        b.Property(x => x.DepositAmount);
        b.Property(x => x.Status);
        b.Property(x => x.TerminationReason);
    }
}
public class RoomStayConfiguration : IEntityTypeConfiguration<RoomStay>
{
    public void Configure(EntityTypeBuilder<RoomStay> b) { b.ToTable("room_stays"); b.HasIndex(x => x.RoomId); }
}
public class TariffRateConfiguration : IEntityTypeConfiguration<TariffRate>
{
    public void Configure(EntityTypeBuilder<TariffRate> b) { b.ToTable("tariff_rates"); b.HasIndex(x => new { x.Type, x.EffectiveFrom, x.TierOrder }).IsUnique(); }
}
public class MeterReadingConfiguration : IEntityTypeConfiguration<UtilityMeterReading>
{
    public void Configure(EntityTypeBuilder<UtilityMeterReading> b)
    {
        b.ToTable("utility_meter_readings");
        b.HasIndex(x => new { x.RoomId, x.BillingMonth }).IsUnique(); // BR-05
        b.HasOne(x => x.Room).WithMany().HasForeignKey(x => x.RoomId).OnDelete(DeleteBehavior.Restrict);
    }
}
public class UtilityBillConfiguration : IEntityTypeConfiguration<UtilityBill>
{
    public void Configure(EntityTypeBuilder<UtilityBill> b)
    {
        b.ToTable("utility_bills");
        b.HasIndex(x => x.ReadingId).IsUnique();
        b.HasOne(x => x.Room).WithMany().HasForeignKey(x => x.RoomId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Reading).WithMany().HasForeignKey(x => x.ReadingId);
        b.HasMany(x => x.Shares).WithOne().HasForeignKey(x => x.BillId);
        b.HasMany(x => x.Payments).WithOne().HasForeignKey(x => x.BillId);
        b.Property(x => x.PenaltyAmount);
        b.Property(x => x.TotalAmount);
        b.Property(x => x.PaidAmount).IsConcurrencyToken(); // no double payment
        b.Property(x => x.Status);
    }
}
public class BillShareConfiguration : IEntityTypeConfiguration<StudentBillShare>
{
    public void Configure(EntityTypeBuilder<StudentBillShare> b)
    {
        b.ToTable("student_bill_shares");
        b.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
    }
}
public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> b) { b.ToTable("payments"); b.HasIndex(x => x.ReceiptNo).IsUnique(); }
}
public class GatePassConfiguration : IEntityTypeConfiguration<GatePassQr>
{
    public void Configure(EntityTypeBuilder<GatePassQr> b)
    {
        b.ToTable("gate_pass_qrs");
        b.HasIndex(x => x.TokenPayload).IsUnique();
        b.HasOne(x => x.Contract).WithMany().HasForeignKey(x => x.ContractId);
        b.Property(x => x.ExpiresAt);
        b.Property(x => x.IsRevoked);
    }
}
public class GateLogConfiguration : IEntityTypeConfiguration<GateAccessLog>
{
    public void Configure(EntityTypeBuilder<GateAccessLog> b)
    {
        b.ToTable("gate_access_logs");
        b.HasIndex(x => new { x.GatePassQrId, x.ScannedAt });
        b.HasOne(x => x.GatePassQr).WithMany().HasForeignKey(x => x.GatePassQrId);
    }
}
