using BuildingBlocks.Web;
using BuildingBlocks.EFCore;
using FluentValidation;
using Identity.Data;
using Identity.Data.Seed;
using Identity.Identity.Features.RegisteringNewUser;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace Identity.Extensions;

public static class InfrastructureExtensions
{
    public static WebApplicationBuilder AddIdentityModules(this WebApplicationBuilder builder)
    {
        builder.AddMinimalEndpoints(assemblies: typeof(IdentityRoot).Assembly);
        builder.Services.AddValidatorsFromAssembly(typeof(IdentityRoot).Assembly);
        
        builder.Services
            .AddOptions<AdminOptions>()
            .Bind(builder.Configuration.GetSection("UserSeeds:Admin"))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        builder.AddCustomDbContext<IdentityContext>(nameof(Identity));
        builder.Services.AddScoped<IDataSeeder, IdentityDataSeeder>();
        
        builder.Services.AddScoped<RegisterNewUserHandler>();
        
        builder.AddCustomIdentityServer();

        return builder;
    }

    public static WebApplication UseIdentityModules(this WebApplication app)
    {
        app.UseIdentityServer();
        app.UseMigration<IdentityContext>();
        
        return app;
    }

}