using DormHub.Application.Common.Interfaces;
using DormHub.Infrastructure.Documents;
using DormHub.Infrastructure.Persistence;
using DormHub.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
namespace DormHub.Infrastructure;
using DormHub.Application.Common;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;
        services.AddDbContext<DormHubDbContext>(o => o.UseNpgsql(config.GetConnectionString("Default")).UseSnakeCaseNamingConvention());
        services.AddScoped<IApplicationDbContext>(p => p.GetRequiredService<DormHubDbContext>());
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddSingleton<IQrService, HmacQrGenerator>();
        services.AddSingleton<IReceiptPdfGenerator, ReceiptPdfGenerator>();

        var penaltyRate = config.GetValue("Billing:LatePenaltyRate", 0.05m);
        if (penaltyRate is < 0 or > 1)
            throw new InvalidOperationException("Billing:LatePenaltyRate must be between 0 and 1.");
        services.AddSingleton(new BillingOptions(penaltyRate));

        return services;
    }
}
