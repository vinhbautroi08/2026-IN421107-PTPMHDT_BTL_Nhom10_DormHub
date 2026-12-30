using DormHub.Application.Common.Behaviors;
using DormHub.Domain.Services;
using Microsoft.Extensions.DependencyInjection;
namespace DormHub.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;
        services.AddMediatR(c =>
        {
            c.RegisterServicesFromAssembly(assembly);
            c.AddOpenBehavior(typeof(ValidationBehavior<,>));
            c.AddOpenBehavior(typeof(AuditLoggingBehavior<,>));
        });
        services.AddValidatorsFromAssembly(assembly);
        services.AddSingleton<IUtilityPricingStrategy, TieredPricingStrategy>();
        return services;
    }
}
