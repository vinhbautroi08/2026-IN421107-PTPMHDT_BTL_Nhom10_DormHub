using DormHub.Application.Common.Interfaces;
using DormHub.Infrastructure.Documents;
using DormHub.Infrastructure.Persistence;
using DormHub.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
namespace DormHub.Infrastructure;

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
        return services;
    }
}
