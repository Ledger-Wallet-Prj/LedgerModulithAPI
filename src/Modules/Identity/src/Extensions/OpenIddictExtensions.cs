using BuildingBlocks.Web;
using Identity.Configurations;
using Identity.Data;
using Identity.Identity.Constants;
using Identity.Identity.Models;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using static OpenIddict.Abstractions.OpenIddictConstants;


namespace Identity.Extensions;

public static class OpenIddictExtensions
{
    public static WebApplicationBuilder AddCustomOpenIddict(this WebApplicationBuilder builder)
    {
        builder.Services.AddValidateOptions<AuthOptions>();
        AuthOptions authOptions = builder.Configuration.GetOptions<AuthOptions>(nameof(AuthOptions));
        
        builder.Services.AddIdentity<User, Role>(config =>
            {
                // Password settings.
                config.Password.RequiredLength = 6;
                config.Password.RequireDigit = true;
                config.Password.RequireNonAlphanumeric = true;
                config.Password.RequireUppercase = true;
                config.Password.RequireLowercase = true;
                config.Password.RequiredUniqueChars = 1;
                
                // Lockout settings.
                config.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
                config.Lockout.MaxFailedAccessAttempts = 5;
                config.Lockout.AllowedForNewUsers = true;
                
                // User settings.
                config.User.AllowedUserNameCharacters =
                    "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+";
                config.User.RequireUniqueEmail = true;
                
                // Signin settings.
                // config.SignIn.RequireConfirmedEmail = true;
                // config.SignIn.RequireConfirmedPhoneNumber = true;
                // config.SignIn.RequireConfirmedAccount = true;
            })
            .AddEntityFrameworkStores<IdentityContext>()
            .AddDefaultTokenProviders();


        builder.Services.AddOpenIddict()
            // Register the OpenIddict core components.
            .AddCore(options =>
            {
                // Configure OpenIddict to use the Entity Framework Core stores and models.
                options.UseEntityFrameworkCore()
                    .UseDbContext<IdentityContext>();
            })
            .AddServer(options =>
            {
                // Enable the token endpoint.
                options.SetTokenEndpointUris("/connect/token");
                options.SetIssuer(new Uri(authOptions.IssuerUri));

                options.AllowPasswordFlow();
                options.AllowRefreshTokenFlow();

                // Enable the client credentials flow.
                // options.AllowClientCredentialsFlow();

                options.RegisterScopes(
                    Scopes.OpenId, Scopes.Profile, Scopes.Email, Scopes.Roles, Scopes.OfflineAccess,
                    Constants.StandardScopes.IdentityApi,
                    Constants.StandardScopes.WalletApi,
                    Constants.StandardScopes.LedgerModularMonolith);

                options.SetAccessTokenLifetime(TimeSpan.FromHours(1));
                options.SetIdentityTokenLifetime(TimeSpan.FromHours(1));
                
                options.DisableAccessTokenEncryption();

                // Register the signing and encryption credentials.
                if (builder.Environment.IsDevelopment())
                {
                    options.AddDevelopmentEncryptionCertificate();
                    options.AddDevelopmentSigningCertificate();
                }
                else
                {
                    // Production: load real certs from a mounted secret.
                    // options.AddEncryptionCertificate(cert1);
                    // options.AddSigningCertificate(cert2);
                }

                // Register the ASP.NET Core host and configure the ASP.NET Core options.
                var aspNetCoreBuilder = options.UseAspNetCore()
                    .EnableTokenEndpointPassthrough(); // lets our own minimal endpoint handle /connect/token

                if (builder.Environment.IsDevelopment())
                    aspNetCoreBuilder.DisableTransportSecurityRequirement(); // allow HTTP for local dev only

            });
            // .AddValidation(options =>
            // {
            //     options.UseLocalServer();
            //     options.UseAspNetCore();
            // });
        
        return builder;
    }
}