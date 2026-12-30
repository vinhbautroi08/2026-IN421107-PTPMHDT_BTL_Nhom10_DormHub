using DormHub.Domain.Common;
using DormHub.Domain.Enums;
namespace DormHub.Domain.Entities;

public class TariffRate : BaseEntity
{
    public UtilityType Type { get; init; }
    public DateOnly EffectiveFrom { get; init; }
    public int TierOrder { get; init; }
    public int? UpTo { get; init; } // cumulative upper bound, null = unlimited
    public decimal UnitPrice { get; init; }
}

public class UtilityMeterReading : BaseEntity
{
    public Guid RoomId { get; init; }
    public Room? Room { get; set; }
    public required string BillingMonth { get; init; } // yyyy-MM
    public int ElectricOld { get; init; }
    public int ElectricNew { get; init; }
    public int WaterOld { get; init; }
    public int WaterNew { get; init; }

    /// <summary>BR-05.</summary>
    public void ValidateReadings()
    {
        if (ElectricOld < 0 || WaterOld < 0 || ElectricNew < ElectricOld || WaterNew < WaterOld)
            throw new DomainException("INVALID_METER_READING", "New index must not be lower than the old index.");
    }
}

public class StudentBillShare : BaseEntity
{
    public Guid BillId { get; init; }
    public Guid StudentId { get; init; }
    public Student? Student { get; set; }
    public int Days { get; init; }
    public decimal Amount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal Outstanding => Amount - PaidAmount;
}

public class Payment : BaseEntity
{
    public Guid BillId { get; init; }
    public Guid? StudentId { get; init; }
    public decimal Amount { get; init; }
    public PaymentMethod Method { get; init; }
    public DateTime PaidAt { get; init; }
    public required string ReceiptNo { get; init; }
}

public class UtilityBill : BaseEntity
{
    public Guid RoomId { get; init; }
    public Room? Room { get; set; }
    public Guid ReadingId { get; init; }
    public UtilityMeterReading? Reading { get; set; }
    public required string BillingMonth { get; init; }
    public decimal ElectricAmount { get; init; }
    public decimal WaterAmount { get; init; }
    public decimal PenaltyAmount { get; private set; }
    public decimal TotalAmount { get; private set; }
    public decimal PaidAmount { get; private set; }
    public DateOnly DueDate { get; init; }
    public BillStatus Status { get; private set; } = BillStatus.Unpaid;
    public List<StudentBillShare> Shares { get; } = [];
    public List<Payment> Payments { get; } = [];

    /// <summary>Splits the total in proportion to days stayed; the last share absorbs rounding.</summary>
    public void Split(IReadOnlyList<(Guid StudentId, int Days)> stays)
    {
        TotalAmount = ElectricAmount + WaterAmount;
        var totalDays = stays.Sum(s => s.Days);
        if (totalDays <= 0) throw new DomainException("NO_OCCUPANT", "Nobody stayed in the room this month.");
        decimal assigned = 0;
        for (var i = 0; i < stays.Count; i++)
        {
            var amount = i == stays.Count - 1
                ? TotalAmount - assigned
                : Math.Floor(TotalAmount * stays[i].Days / totalDays);
            assigned += amount;
            Shares.Add(new StudentBillShare { BillId = Id, StudentId = stays[i].StudentId, Days = stays[i].Days, Amount = amount });
        }
        if (TotalAmount == 0) Status = BillStatus.Paid;
    }

    public void ApplyLatePenalty(DateOnly today, decimal rate = 0.05m)
    {
        if (Status != BillStatus.Unpaid || today <= DueDate) return;
        foreach (var share in Shares.Where(s => s.Outstanding > 0))
        {
            var penalty = Math.Round(share.Outstanding * rate, 0);
            share.Amount += penalty;
            PenaltyAmount += penalty;
        }
        TotalAmount = ElectricAmount + WaterAmount + PenaltyAmount;
        Status = BillStatus.Overdue;
    }

    /// <summary>Full or partial payment, for one student or the whole room.</summary>
    public Payment RecordPayment(decimal amount, Guid? studentId, PaymentMethod method, DateTime now)
    {
        var targets = Shares.Where(s => studentId == null || s.StudentId == studentId).ToList();
        if (amount <= 0 || amount > targets.Sum(s => s.Outstanding))
            throw new DomainException("INVALID_PAYMENT_AMOUNT", "Amount must be positive and not exceed the outstanding balance.");
        var left = amount;
        foreach (var share in targets)
        {
            var part = Math.Min(left, share.Outstanding);
            share.PaidAmount += part;
            left -= part;
        }
        PaidAmount += amount;
        if (PaidAmount >= TotalAmount) Status = BillStatus.Paid;
        var payment = new Payment
        {
            BillId = Id, StudentId = studentId, Amount = amount, Method = method, PaidAt = now,
            ReceiptNo = $"RC{now:yyyyMMddHHmmss}-{Guid.NewGuid().ToString()[..4].ToUpperInvariant()}"
        };
        Payments.Add(payment);
        return payment;
    }
}
