using System.Security.Claims;
using DormHub.Application.Common.Interfaces;
using DormHub.Application.Features.Contracts.Commands;
using DormHub.Domain.Enums;
using MediatR;
namespace DormHub.Api;

public class CurrentUser(IHttpContextAccessor http) : ICurrentUser
{
    private ClaimsPrincipal? User => http.HttpContext?.User;
    public Guid? Id => Guid.TryParse(User?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
    public string? Username => User?.Identity?.Name;
    public RoleType? Role => Enum.TryParse<RoleType>(User?.FindFirstValue(ClaimTypes.Role), out var r) ? r : null;
}

public class MaintenanceService(IServiceScopeFactory scopes, ILogger<MaintenanceService> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<ISender>().Send(new RunDailyMaintenanceCommand(), ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException) { log.LogError(ex, "Maintenance failed"); }
        } while (await timer.WaitForNextTickAsync(ct));
    }
}
