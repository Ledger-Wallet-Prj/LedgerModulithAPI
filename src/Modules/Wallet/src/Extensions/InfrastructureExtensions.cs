using BuildingBlocks.Web;
using FluentValidation;
using Microsoft.AspNetCore.Builder;

namespace Wallet.Extensions;

public static class InfrastructureExtensions
{
    public static WebApplicationBuilder AddWalletModules(this WebApplicationBuilder builder)
    {
        builder.AddMinimalEndpoints(assemblies: typeof(InfrastructureExtensions).Assembly);
        builder.Services.AddValidatorsFromAssembly(typeof(WalletRoot).Assembly);
        
        return builder;
    }
    
    public static WebApplication UseWalletModules(this WebApplication app)
    {
        return app;
    }
}