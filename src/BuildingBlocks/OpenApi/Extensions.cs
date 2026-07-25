using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Builder;
using Scalar.AspNetCore;

namespace BuildingBlocks.OpenApi;


/// <summary>
/// Provides extension methods for registering and configuring
/// OpenAPI documentation using ASP.NET Core OpenAPI and Scalar UI.
/// </summary>
public static class Extensions
{
    public static IServiceCollection AddAspnetOpenApi(this IServiceCollection services)
    {
        
        /*
         * List of OpenAPI document versions.
         *
         * This allows supporting multiple API versions:
         *
         * v1 -> /openapi/v1.json
         * v2 -> /openapi/v2.json
         *
         */
        string[] versions = ["v1"];

        foreach (string description in versions)
        {
            services.AddOpenApi(description, options =>
            {
                options.AddDocumentTransformer<SecuritySchemeDocumentTransformer>();
            });
        }
        
        return services;
    }
    
    public static IApplicationBuilder UseAspnetOpenApi(this WebApplication app)
    {
        app.MapOpenApi();

        // Add scalar ui
        app.MapScalarApiReference(
            redocOptions =>
            {
                /*
                 * Defines where Scalar should find
                 * the OpenAPI JSON document.
                 *
                 * Example:
                 *
                 * /openapi/v1.json
                 */
                redocOptions.WithOpenApiRoutePattern("/openapi/{documentName}.json");
            });

        return app;
    }
}