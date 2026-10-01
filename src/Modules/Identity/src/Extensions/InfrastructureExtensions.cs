using BuildingBlocks.Web;
using BuildingBlocks.EFCore;
using FluentValidation;
using Identity.Data;
using Microsoft.AspNetCore.Builder;

namespace Identity.Extensions;

public static class InfrastructureExtensions
{
    public static WebApplicationBuilder AddIdentityModules(this WebApplicationBuilder builder)
    {
        builder.AddMinimalEndpoints(assemblies: typeof(IdentityRoot).Assembly);
        builder.Services.AddValidatorsFromAssembly(typeof(IdentityRoot).Assembly);

        builder.Services.AddCustomDbContext<IdentityContext>(builder.Configuration, nameof(PostgresOptions.Identity));

        builder.Services.AddKafkaAuthConsumer(builder.Configuration);
        return builder;
    }

    public static WebApplication UseIdentityModules(this WebApplication app)
    {
        app.UseMigration<IdentityContext>();
        
        return app;
    }
}