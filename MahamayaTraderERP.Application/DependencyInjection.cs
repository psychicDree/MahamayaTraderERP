using System.Reflection;
using FluentValidation;
using MahamayaTraderERP.Application.Authentication;
using MahamayaTraderERP.Application.Common.Behaviors;
using Microsoft.Extensions.DependencyInjection;

namespace MahamayaTraderERP.Application;

/// <summary>Registers the application layer's services with the DI container.</summary>
public static class DependencyInjection
{
    /// <summary>
    /// Adds application services: MediatR handlers, the FluentValidation pipeline,
    /// and the authentication orchestrator.
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        Assembly assembly = typeof(DependencyInjection).Assembly;

        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(assembly);
            cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });

        services.AddValidatorsFromAssembly(assembly);
        services.AddScoped<IAuthenticationService, AuthenticationService>();

        return services;
    }
}
