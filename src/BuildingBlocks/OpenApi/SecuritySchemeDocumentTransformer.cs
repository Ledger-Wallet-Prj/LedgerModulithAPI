using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace BuildingBlocks.OpenApi;

/// <summary>
/// Modifies the generated OpenAPI document.
///
/// This transformer adds authentication definitions:
///
/// 1. JWT Bearer authentication
/// 2. API Key authentication
///
/// These definitions allow Scalar UI to display authentication inputs.
/// </summary>
internal sealed class SecuritySchemeDocumentTransformer : IOpenApiDocumentTransformer
{
    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken
    )
    {
        document.Components ??= new OpenApiComponents();

        // Initialize with the correct interface type
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();

        /*
         * Defines supported authentication methods.
         */
        Dictionary<string, IOpenApiSecurityScheme> securitySchemes = new()
        {
            ["Bearer"] = new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description =
                    "Enter 'Bearer' [space] and your token in the text input below.\n\nExample: 'Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...'",
            },
            ["ApiKey"] = new OpenApiSecurityScheme
            {
                Name = "X-API-KEY",
                Type = SecuritySchemeType.ApiKey,
                In = ParameterLocation.Header,
                Description =
                    "Enter your API key in the text input below.\n\nExample: '12345-abcdef'",
            },
        };

        /*
         * Adds authentication schemes
         * into the OpenAPI document.
         *
         * TryAdd prevents duplicate entries.
         */
        foreach (var (key, scheme) in securitySchemes)
        {
            document.Components.SecuritySchemes.TryAdd(key, scheme);
        }

        return Task.CompletedTask;
    }
}