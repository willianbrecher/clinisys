using CliniSys.Application.Behaviours;
using CliniSys.Application.Common.Interfaces;
using CliniSys.Application.Common.Scheduling;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace CliniSys.Application;

/// <summary>Registers all Application-layer services.</summary>
public static class DependencyInjection
{
    /// <summary>Adds MediatR, FluentValidation validators, the validation pipeline behaviour, and the clinic clock.</summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(assembly));
        services.AddValidatorsFromAssembly(assembly);
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehaviour<,>));
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IClinicClock, ClinicClock>();
        return services;
    }
}
