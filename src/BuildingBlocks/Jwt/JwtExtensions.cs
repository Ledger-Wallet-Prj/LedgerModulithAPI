using System.ComponentModel.DataAnnotations;
using BuildingBlocks.Authorization;
using BuildingBlocks.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;

namespace BuildingBlocks.Jwt;

public sealed class JwtOptions
{
    /// <summary>
    /// Identity provider URL responsible for issuing tokens (IdentityServer,Keycloak).
    /// </summary>
    [Required]
    public string Authority { get; set; } = string.Empty;

    /// <summary>
    /// Expected JWT audience.
    /// </summary>
    [Required]
    [MinLength(1)]
    public IReadOnlyList<string> ValidAudiences { get; set; } = [];

    /// <summary>
    /// Controls whether metadata discovery requires HTTPS.
    /// </summary>
    public bool RequireHttpsMetadata { get; set; } = false;

    /// <summary>Internal OIDC discovery URL when Authority isn't reachable from the API.</summary>
    public string? MetadataAddress { get; set; }
}

/// <summary>
/// Provides extension methods for configuring JWT authentication.
///
/// This allows any ASP.NET Core project to enable JWT authentication
/// by simply calling:
///
/// builder.Services.AddJwt();
///
/// </summary>
public static class JwtExtensions
{
    public static IServiceCollection AddJwtAuthentication(this IServiceCollection services,
        IConfiguration configuration)
    {
        // Bind Jwt settings from configuration
        JwtOptions jwtOptions = configuration.GetOptions<JwtOptions>(nameof(Jwt));

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.Authority = jwtOptions.Authority;
                // options.Audience = jwtOptions.Audience;
                options.RequireHttpsMetadata = jwtOptions.RequireHttpsMetadata;

                if (!string.IsNullOrEmpty(jwtOptions.MetadataAddress))
                    options.MetadataAddress = jwtOptions.MetadataAddress;

                // Defines JWT validation rules.
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuers = [jwtOptions.Authority],
                    ValidateAudience = true,
                    ValidAudiences = jwtOptions.ValidAudiences,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(2), // Reduce default clock skew
                    ValidateIssuerSigningKey = true,
                    NameClaimType = "name", // Map "name" claim to User.Identity.Name
                    RoleClaimType = AppClaimTypes.Role, // Map "role" claim to User.IsInRole()
                };

                // Preserve ALL claims from the token (including "sub")
                options.MapInboundClaims = false;

                options.Events = new JwtBearerEvents
                {
                    OnAuthenticationFailed = context =>
                    {
                        var logger = context.HttpContext.RequestServices
                            .GetRequiredService<ILoggerFactory>()
                            .CreateLogger("JwtAuthentication");

                        logger.LogError(
                            context.Exception,
                            "JWT authentication failed: {ExceptionType} - {Message}",
                            context.Exception.GetType().Name,
                            context.Exception.Message);

                        return Task.CompletedTask;
                    },

                    OnTokenValidated = context =>
                    {
                        var logger = context.HttpContext.RequestServices
                            .GetRequiredService<ILoggerFactory>()
                            .CreateLogger("JwtAuthentication");

                        logger.LogInformation(
                            "JWT successfully validated. Subject: {Subject}",
                            context.Principal?.FindFirst("sub")?.Value);

                        return Task.CompletedTask;
                    },

                    OnChallenge = context =>
                    {
                        var logger = context.HttpContext.RequestServices
                            .GetRequiredService<ILoggerFactory>()
                            .CreateLogger("JwtAuthentication");

                        logger.LogWarning(
                            "JWT challenge. Error: {Error}, Description: {Description}",
                            context.Error,
                            context.ErrorDescription);

                        return Task.CompletedTask;
                    }
                };
            });

        return services;
    }
}