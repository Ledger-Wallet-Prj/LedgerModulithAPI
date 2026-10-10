using BuildingBlocks.EFCore;
using BuildingBlocks.Web;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
// using Wallet.Data;

namespace Wallet.Extensions;

public static class InfrastructureExtensions
{
    public static WebApplicationBuilder AddWalletModules(this WebApplicationBuilder builder)
    {
        builder.AddMinimalEndpoints(assemblies: typeof(InfrastructureExtensions).Assembly);
        builder.Services.AddValidatorsFromAssembly(typeof(WalletRoot).Assembly);

        // builder.Services.AddCustomDbContext<WalletContext>(builder.Configuration, nameof(PostgresOptions.Wallet));
        builder.Services.AddWalletEventStore(builder.Configuration);
        
        return builder;
    }

    public static WebApplication UseWalletModules(this WebApplication app)
    {
        // app.UseMigration<WalletContext>();

        return app;
    }
}