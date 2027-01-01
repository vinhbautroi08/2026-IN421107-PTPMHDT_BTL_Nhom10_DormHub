using DormHub.Application.Features.Dashboard.Queries;
using DormHub.Application.Features.GatePasses.Commands;
using DormHub.Application.Features.Utilities.Commands;
using DormHub.Domain.Common;
using DormHub.Domain.Enums;
using Microsoft.EntityFrameworkCore;
namespace DormHub.Application.UnitTests;

public class DashboardHandlerTests
{
    [Fact]
    public async Task Summary_ShowsOccupancyPerBuilding()
    {
        var host = await TestHost.CreateAsync();

        var summary = await host.Sender.Send(new GetDashboardSummaryQuery());

        summary.Occupancy.Should().BeEquivalentTo(new[]
        {
            new OccupancyDto("Tòa A (Nam)", 1, 5),
            new OccupancyDto("Tòa B (Nữ)", 0, 4),
        });
        summary.Money.Should().BeEmpty();
        summary.TopLate.Should().BeEmpty();
    }

    [Fact]
    public async Task Summary_ShowsCollectedAndOutstandingMoney()
    {
        var host = await TestHost.CreateAsync();
        var today = VietnamTime.Today(host.Clock.GetUtcNow().UtcDateTime);
        var month = today.AddMonths(-1).ToString("yyyy-MM");
        var roomId = (await host.Db.Contracts.SingleAsync()).RoomId;
        await host.Sender.Send(new RecordMeterReadingCommand(roomId, month, 0, 100, 0, 10)); // 255,000 VND
        await host.Sender.Send(new GenerateUtilityBillsCommand(month, today.AddDays(10)));
        var billId = (await host.Db.UtilityBills.SingleAsync()).Id;
        await host.Sender.Send(new RecordPaymentCommand(billId, 100_000, PaymentMethod.Cash, null));

        var summary = await host.Sender.Send(new GetDashboardSummaryQuery());

        summary.Money.Should().ContainSingle().Which.Should().Be(new MonthlyMoneyDto(month, 100_000, 155_000));
    }

    [Fact]
    public async Task Summary_CountsLateEntries()
    {
        var host = await TestHost.CreateAsync(RoleType.Guard);
        host.CurrentUser.Id = (await host.Db.Users.SingleAsync(u => u.Username == "guard")).Id;
        var token = (await host.Db.GatePassQrs.SingleAsync()).Token;
        var local = VietnamTime.ToLocal(host.Clock.GetUtcNow().UtcDateTime);
        host.Clock.Advance(local.Date.AddDays(1).AddHours(23) - local); // tomorrow 23:00 Vietnam time
        await host.Sender.Send(new ScanGatePassQrCommand(token, GateDirection.In));

        var summary = await host.Sender.Send(new GetDashboardSummaryQuery());

        var late = summary.TopLate.Should().ContainSingle().Subject;
        late.StudentCode.Should().Be("SV0001");
        late.Count.Should().Be(1);
    }
}
