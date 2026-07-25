using BuildingBlocks.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace BuildingBlocks.Jwt;

public sealed class JwtOptions
{
    
    /// <summary>
    /// Identity provider URL responsible for issuing tokens (IdentityServer,Keycloak).
    /// </summary>
    public string Authority { get; set; } = string.Empty;
    
    /// <summary>
    /// Expected JWT audience.
    /// </summary>
    public string Audience { get; set; } = string.Empty;
    
    /// <summary>
    /// Controls whether metadata discovery requires HTTPS.
    /// </summary>
    public bool RequireHttpsMetadata { get; set; } = false;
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
    public static IServiceCollection AddJwt(this IServiceCollection services)
    {
        // Bind Jwt settings from configuration
        JwtOptions jwtOptions = services.GetOptions<JwtOptions>(nameof(Jwt)); 
        
        Console.WriteLine($"Authority: {jwtOptions.Authority} Audience: {jwtOptions.Audience} Metadata: {jwtOptions.RequireHttpsMetadata}");

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.Authority = jwtOptions.Authority;
                options.Audience = jwtOptions.Audience;
                options.RequireHttpsMetadata = jwtOptions.RequireHttpsMetadata;

                
                // Defines JWT validation rules.
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuers = [jwtOptions.Authority],
                    ValidateAudience = true,
                    ValidAudiences = [jwtOptions.Audience],
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(2), // Reduce default clock skew
                    // For IdentityServer4/Duende, we should also validate the signing key
                    ValidateIssuerSigningKey = true,
                    NameClaimType = "name", // Map "name" claim to User.Identity.Name
                    RoleClaimType = "role", // Map "role" claim to User.IsInRole()
                };

                // Preserve ALL claims from the token (including "sub")
                options.MapInboundClaims = false;
            });

        services.AddAuthorization(options => { });
        
        return services;
    }
}