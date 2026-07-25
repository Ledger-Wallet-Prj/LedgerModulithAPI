using System.Reflection;
using BuildingBlocks.Utils;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Scrutor;

namespace BuildingBlocks.Web;

/// <summary>
/// Provides extension methods for automatically discovering, registering, and mapping Minimal API endpoints.
///
/// Any class implementing <see cref="IMinimalEndpoint"/> will be automatically found and registered in Dependency Injection.
/// </summary>
public static class MinimalApiExtensions
{
    /// <summary>
    /// Scans assemblies for classes implementing
    /// <see cref="IMinimalEndpoint"/> and registers them
    /// in the Dependency Injection container.
    /// </summary>
    public static IServiceCollection AddMinimalEndpoints(
        this WebApplicationBuilder applicationBuilder,
        ServiceLifetime lifetime = ServiceLifetime.Scoped,
        params Assembly[] assemblies)
    {
        // If assemblies are provided, use them.
        // Otherwise, automatically discover project assemblies.
        Assembly[] scanAssemblies = assemblies.Any()
            ? assemblies
            : TypeProvider.GetReferencedAssemblies(Assembly.GetCallingAssembly())
                .Concat(TypeProvider.GetApplicationPartAssemblies(Assembly.GetCallingAssembly()))
                .Distinct()
                .ToArray();

        // Scrutor scans all assemblies and registers every class
        // implementing IMinimalEndpoint.
        applicationBuilder.Services.Scan(scan => scan
            .FromAssemblies(scanAssemblies)
            // Find all classes assignable to IMinimalEndpoint.
            .AddClasses(classes => classes.AssignableTo(typeof(IMinimalEndpoint)))
            // Allows multiple endpoint implementations.
            .UsingRegistrationStrategy(RegistrationStrategy.Append)
            // Register them as IMinimalEndpoint.
            .As<IMinimalEndpoint>()
            // Apply requested lifetime.
            .WithLifetime(lifetime));

        return applicationBuilder.Services;
    }

    /// <summary>
    /// Resolves all registered <see cref="IMinimalEndpoint"/>
    /// implementations and calls their MapEndpoint() method.
    /// </summary>
    public static IEndpointRouteBuilder MapMinimalEndpoints(this IEndpointRouteBuilder builder)
    {
        // Create a temporary DI scope.
        IServiceScope scope = builder.ServiceProvider.CreateScope();

        // Resolve every registered endpoint.
        IEnumerable<IMinimalEndpoint> endpoints = scope.ServiceProvider.GetServices<IMinimalEndpoint>();

        // Let each endpoint register its own routes.
        foreach (IMinimalEndpoint endpoint in endpoints)
            endpoint.MapEndpoint(builder);

        return builder;
    }
}