using BuildingBlocks.Web;
using FluentValidation;
using Microsoft.AspNetCore.Builder;

namespace Ledger.Extensions;

public static class InfrastructureExtensions
{
    public static WebApplicationBuilder AddIdentityModules(this WebApplicationBuilder builder)
    {
        builder.AddMinimalEndpoints(assemblies: typeof(LedgerRoot).Assembly);
        builder.Services.AddValidatorsFromAssembly(typeof(LedgerRoot).Assembly);
        
        builder.Services.AddIdentityEventStore(builder.Configuration);

        return builder;
    }

    public static WebApplication UseIdentityModules(this WebApplication app)
    {
        return app;
    }
}