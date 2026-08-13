using BuildingBlocks.Web;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Wallet.Configurations;

namespace Wallet.Extensions;

public static class InfrastructureExtensions
{
    public static WebApplicationBuilder AddWalletModules(this WebApplicationBuilder builder)
    {
        // AuthOptions authOptions = builder.Configuration.GetOptions<AuthOptions>(nameof(AuthOptions));

        builder.AddMinimalEndpoints(assemblies: typeof(InfrastructureExtensions).Assembly);
        builder.Services.AddValidatorsFromAssembly(typeof(WalletRoot).Assembly);
        
        builder.Services.AddOpenIddict()
            .AddValidation(options =>
            {
                options.UseLocalServer();

                // options.AddAudiences("wallet_api");        // reject tokens without this audience

                options.UseAspNetCore();
            });
        
        return builder;
    }
    
    public static WebApplication UseWalletModules(this WebApplication app)
    {
        return app;
    }
}