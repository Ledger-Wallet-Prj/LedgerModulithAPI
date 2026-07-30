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

        AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
        
        builder.Services.AddValidateOptions<PostgresOptions>();
        
        builder.Services.AddDbContext<TContext>(
            (options) =>
            {
                var postgresOptions = builder.Configuration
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

                options.ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning));
            }
        );

        // builder.Services.AddScoped<ISeedManager, SeedManager>();
        builder.Services.AddScoped<IDbContext>(sp => sp.GetRequiredService<TContext>());
        
        return builder.Services;
    }
    
    public static IApplicationBuilder UseMigration<TContext>(this IApplicationBuilder app)
        where TContext : DbContext, IDbContext
    {
        MigrateAsync<TContext>(app.ApplicationServices).GetAwaiter().GetResult();

        // SeedAsync(app.ApplicationServices).GetAwaiter().GetResult();

        return app;
    }
    
    private static async Task MigrateAsync<TContext>(IServiceProvider serviceProvider)
        where TContext : DbContext, IDbContext
    {
        await using var scope = serviceProvider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<TContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<TContext>>();

        IEnumerable<string> pendingMigrations = await context.Database.GetPendingMigrationsAsync();

        string[] migrations = pendingMigrations as string[] ?? pendingMigrations.ToArray();
        
        if (migrations.Any())
        {
            logger.LogInformation("Applying {Count} pending migrations...", migrations.Count());

            await context.Database.MigrateAsync();
            logger.LogInformation("Migrations applied successfully.");
        }
    }

    // private static async Task SeedAsync(IServiceProvider serviceProvider)
    // {
    //     await using var scope = serviceProvider.CreateAsyncScope();
    //
    //     var seedersManager = scope.ServiceProvider.GetRequiredService<ISeedManager>();
    //
    //     await seedersManager.ExecuteSeedAsync();
    // }
    
}