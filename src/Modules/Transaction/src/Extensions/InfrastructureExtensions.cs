using BuildingBlocks.EFCore;
using BuildingBlocks.Web;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Transaction.Data;

namespace Transaction.Extensions;

public static class InfrastructureExtensions
{
    public static WebApplicationBuilder AddTransactionModules(this WebApplicationBuilder builder)
    {
        builder.AddMinimalEndpoints(assemblies: typeof(InfrastructureExtensions).Assembly);
        builder.Services.AddValidatorsFromAssembly(typeof(TransactionRoot).Assembly);
        
        builder.Services.AddCustomDbContext<TransactionContext>(builder.Configuration, nameof(PostgresOptions.Transaction));
        builder.Services.AddTransactionEventStore(builder.Configuration);

        return builder;
    }
    
    public static WebApplication UseTransactionModules(this WebApplication app)
    {
        app.UseMigration<TransactionContext>();

        return app;
    }
}