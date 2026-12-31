using DormHub.Application.Common;
using DormHub.Application.Features.Contracts.Commands;
using DormHub.Application.Features.Utilities.Commands;
using DormHub.Domain.Common;
using DormHub.Domain.Enums;
using Microsoft.EntityFrameworkCore;
namespace DormHub.Application.UnitTests;

public class LatePenaltyTests
{
    /// <summary>Creates a 255,000 VND bill due tomorrow, then moves the clock two days forward.</summary>
    private static async Task<TestHost> OverdueBillAsync()
    {
        var host = await TestHost.CreateAsync();
        var today = VietnamTime.Today(host.Clock.GetUtcNow().UtcDateTime);
        var month = today.AddMonths(-1).ToString("yyyy-MM");
        var roomId = (await host.Db.Contracts.SingleAsync()).RoomId;
        await host.Sender.Send(new RecordMeterReadingCommand(roomId, month, 0, 100, 0, 10));
        await host.Sender.Send(new GenerateUtilityBillsCommand(month, today.AddDays(1)));
        host.Clock.Advance(TimeSpan.FromDays(2));
        return host;
    }

    [Fact]
    public async Task Maintenance_UsesTheConfiguredRate_AndOnlyOnce()
    {
        var host = await OverdueBillAsync();
        var handler = new RunDailyMaintenanceCommandHandler(host.Db, host.Clock, new BillingOptions(0.10m));

        await handler.Handle(new RunDailyMaintenanceCommand(), default);
        await handler.Handle(new RunDailyMaintenanceCommand(), default);

        var bill = await host.Db.UtilityBills.SingleAsync();
        bill.Status.Should().Be(BillStatus.Overdue);
        bill.PenaltyAmount.Should().Be(25_500);
        bill.TotalAmount.Should().Be(280_500);
    }

    [Fact]
    public async Task Maintenance_WithoutConfiguration_DefaultsToFivePercent()
    {
        var host = await OverdueBillAsync();

        await host.Sender.Send(new RunDailyMaintenanceCommand());

        (await host.Db.UtilityBills.SingleAsync()).PenaltyAmount.Should().Be(12_750);
    }
}
