using BuildingBlocks.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Wolverine.EntityFrameworkCore;

namespace BuildingBlocks.EFCore;

public static class EfCoreExtensions
{
    public static IServiceCollection AddCustomDbContext<TContext>(
        this IServiceCollection services,
        IConfiguration configuration,
        string? databaseName) where TContext : DbContext, IDbContext
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databaseName);

        // Enable legacy timestamp behavior for PostgreSQL compatibility.
        AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
        
        PostgresOptions postgresOptions = configuration.GetOptions<PostgresOptions>(nameof(PostgresOptions));
        
        PostgresDatabaseOptions databaseOptions =
            databaseName switch
            {
                nameof(PostgresOptions.Identity) => postgresOptions.Identity,
                nameof(PostgresOptions.Wallet) => postgresOptions.Wallet,
                _ => throw new ArgumentException($"PostgreSQL database '{databaseName}' is not configured.")
            };
        
        if (string.IsNullOrWhiteSpace(databaseOptions.ConnectionString))
            throw new ArgumentException($"Connection string for '{databaseName}' was not found.");
        
        services.AddValidateOptions<PostgresOptions>();
        
        // services.AddDbContext<TContext>(options =>
        //     {
        //         options.UseNpgsql(
        //                 databaseOptions.ConnectionString,
        //                 dbOptions => dbOptions.MigrationsAssembly(typeof(TContext).Assembly.GetName().Name)
        //             )
        //             .UseSnakeCaseNamingConvention();
        //         
        //         // Ignore EF warning when migrations are intentionally pending.
        //         options.ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning));
        //     }
        // );
        
        services.AddDbContextWithWolverineIntegration<TContext>(options =>
        {
            options.UseNpgsql(
                    databaseOptions.ConnectionString,
                    dbOptions => dbOptions.MigrationsAssembly(typeof(TContext).Assembly.GetName().Name))
                .UseSnakeCaseNamingConvention();

            // Ignore EF warning when migrations are intentionally pending.
            options.ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning));
        });
        
        services.AddScoped<ISeedManager, SeedManager>();
        services.AddScoped<IDbContext>(sp => sp.GetRequiredService<TContext>());
        
        return services;
    }
    
    
    
    /// <summary>
    /// Applies pending migrations and executes data seeders.
    /// </summary>
    public static IApplicationBuilder UseMigration<TContext>(this IApplicationBuilder app)
        where TContext : DbContext, IDbContext
    {
        MigrateAsync<TContext>(app.ApplicationServices).GetAwaiter().GetResult();
        SeedAsync(app.ApplicationServices).GetAwaiter().GetResult();

        return app;
    }
    
    
    /// <summary>
    /// Applies all pending EF Core migrations.
    /// </summary>
    private static async Task MigrateAsync<TContext>(IServiceProvider serviceProvider)
        where TContext : DbContext, IDbContext
    {
        await using var scope = serviceProvider.CreateAsyncScope();
        TContext context = scope.ServiceProvider.GetRequiredService<TContext>();
        ILogger<TContext> logger = scope.ServiceProvider.GetRequiredService<ILogger<TContext>>();

        string[] pending = (await context.Database.GetPendingMigrationsAsync()).ToArray();
        logger.LogInformation("{Count} pending migrations found for {Context}.", pending.Length, typeof(TContext).Name);

        // Safe to call even when no migrations exist.
        await context.Database.MigrateAsync(); 
        logger.LogInformation("Migrations applied successfully for {Context}.", typeof(TContext).Name);
        
    }

    /// <summary>
    /// Executes all registered production seeders.
    /// </summary>
    private static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        await using var scope = serviceProvider.CreateAsyncScope();
        ISeedManager seedersManager = scope.ServiceProvider.GetRequiredService<ISeedManager>();
    
        await seedersManager.ExecuteSeedAsync();
    }
    
}