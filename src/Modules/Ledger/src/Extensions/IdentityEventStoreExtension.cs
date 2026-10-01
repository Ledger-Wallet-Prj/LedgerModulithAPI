using BuildingBlocks.EFCore;
using BuildingBlocks.Web;
using JasperFx.Events.Projections;
using Ledger.Ledger.Models.Write;
using Ledger.Ledger.Projections;
using Marten;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Wolverine.Marten;

namespace Ledger.Extensions;

public static class IdentityEventStoreExtension
{
    public static IServiceCollection AddIdentityEventStore(this IServiceCollection services,
        IConfiguration configuration)
    {
        PostgresOptions postgresOptions = configuration.GetOptions<PostgresOptions>(nameof(PostgresOptions));
        PostgresDatabaseOptions identityOptions = postgresOptions.Identity;

        services.AddMarten(options =>
            {
                // Establish the connection string to your Marten database
                options.Connection(identityOptions.ConnectionString);

                options.DatabaseSchemaName = identityOptions.DatabaseSchemaName;

                // Register event types so the async daemon can always deserialize them
                options.Events.AddEventType<UserRegistered>();
                options.Events.AddEventType<UserEmailChanged>();

                // Read model, projected in the same transaction as the event append.
                // Later: ProjectionLifecycle.Async + .AddAsyncDaemon(DaemonMode.HotCold)
                options.Projections.Add<UserReadModelProjection>(ProjectionLifecycle.Inline);
            })
            .UseLightweightSessions()
            .IntegrateWithWolverine() // outbox + transactional middleware
            .ApplyAllDatabaseChangesOnStartup();

        return services;
    }
}