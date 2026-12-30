using DormHub.Application.Common.Interfaces;
using DormHub.Domain.Entities;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
namespace DormHub.Infrastructure.Documents;

public class ReceiptPdfGenerator : IReceiptPdfGenerator
{
    public byte[] Generate(UtilityBill bill, Guid? studentId) => Document.Create(doc => doc.Page(page =>
    {
        page.Size(PageSizes.A5);
        page.Margin(28);
        page.DefaultTextStyle(x => x.FontSize(10));
        page.Header().Column(c =>
        {
            c.Item().Text("BIÊN LAI ĐIỆN NƯỚC KÝ TÚC XÁ").FontSize(15).Bold();
            c.Item().Text($"Phòng {bill.Room!.Building!.Code}-{bill.Room.RoomNumber}, kỳ {bill.BillingMonth}, hạn {bill.DueDate:dd/MM/yyyy}");
        });
        page.Content().PaddingTop(12).Column(c =>
        {
            var r = bill.Reading!;
            c.Spacing(5);
            c.Item().Text($"Điện: {r.ElectricOld} → {r.ElectricNew} ({r.ElectricNew - r.ElectricOld} kWh): {bill.ElectricAmount:N0} đ");
            c.Item().Text($"Nước: {r.WaterOld} → {r.WaterNew} ({r.WaterNew - r.WaterOld} m³): {bill.WaterAmount:N0} đ");
            c.Item().Text($"Phạt trễ hạn: {bill.PenaltyAmount:N0} đ");
            c.Item().Text($"Tổng cả phòng: {bill.TotalAmount:N0} đ").Bold();
            foreach (var s in bill.Shares.Where(s => studentId == null || s.StudentId == studentId))
                c.Item().Text($"{s.Student!.StudentCode} {s.Student.FullName}: {s.Days} ngày, phải trả {s.Amount:N0} đ, đã trả {s.PaidAmount:N0} đ");
            foreach (var p in bill.Payments.Where(p => studentId == null || p.StudentId == studentId).OrderBy(p => p.PaidAt))
                c.Item().Text($"Phiếu thu {p.ReceiptNo}: {p.Amount:N0} đ ngày {p.PaidAt.AddHours(7):dd/MM/yyyy HH:mm}");
        });
        page.Footer().AlignRight().Text("DormHub, Đại học Đồng Tháp").FontSize(8);
    })).GeneratePdf();
}
