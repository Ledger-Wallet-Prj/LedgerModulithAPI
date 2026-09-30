using BuildingBlocks.Web;
using FluentValidation;
using Microsoft.AspNetCore.Builder;

namespace Identity.Extensions;

public static class InfrastructureExtensions
{
    public static WebApplicationBuilder AddIdentityModules(this WebApplicationBuilder builder)
    {
        builder.AddMinimalEndpoints(assemblies: typeof(IdentityRoot).Assembly);
        builder.Services.AddValidatorsFromAssembly(typeof(IdentityRoot).Assembly);

        builder.Services.AddKafkaAuthConsumer(builder.Configuration);

        builder.Services.AddIdentityEventStore(builder.Configuration);

        return builder;
    }

    public static WebApplication UseIdentityModules(this WebApplication app)
    {
        return app;
    }
}