using BuildingBlocks.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace BuildingBlocks.EFCore;

public static class Extensions
{
    public static IServiceCollection AddCustomDbContext<TContext>(
        this WebApplicationBuilder builder,
        string? connectionName
    ) where TContext : DbContext, IDbContext
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionName);

        // Enable legacy timestamp behavior for PostgreSQL compatibility.
        AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
        
        builder.Services.AddValidateOptions<PostgresOptions>();
        
        builder.Services.AddDbContext<TContext>(
            (options) =>
            {
                PostgresOptions? postgresOptions = builder.Configuration
                    .GetSection(nameof(PostgresOptions))
                    .Get<PostgresOptions>();

                if (postgresOptions is null
                    || !postgresOptions.ConnectionString.TryGetValue(connectionName, out var connectionString)
                    || string.IsNullOrWhiteSpace(connectionString))
                {
                    throw new ArgumentException($"Connection string '{connectionName}' not found.");
                }

                options
                    .UseNpgsql(
                        connectionString,
                        dbOptions =>
                        {
                            dbOptions.MigrationsAssembly(typeof(TContext).Assembly.GetName().Name);
                        }
                    )
                    .UseSnakeCaseNamingConvention();
                
                // Ignore EF warning when migrations are intentionally pending.
                options.ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning));
            }
        );

        builder.Services.AddScoped<ISeedManager, SeedManager>();
        builder.Services.AddScoped<IDbContext>(sp => sp.GetRequiredService<TContext>());
        
        return builder.Services;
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