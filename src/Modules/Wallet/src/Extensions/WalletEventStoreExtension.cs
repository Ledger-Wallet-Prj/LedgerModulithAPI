using BuildingBlocks.EFCore;
using BuildingBlocks.Web;
using JasperFx.Events.Projections;
using Marten;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Wallet.Wallet;
using Wallet.Wallet.Models.Projections;
using Wallet.Wallet.Models.Read;
using Wolverine.Marten;

namespace Wallet.Extensions;

public static class WalletEventStoreExtension
{
    public static IServiceCollection AddWalletEventStore(this IServiceCollection services, IConfiguration configuration)
    {
        PostgresOptions postgresOptions = configuration.GetOptions<PostgresOptions>(nameof(PostgresOptions));

        services.AddMartenStore<IWalletStore>(options =>
            {
                // Establish the connection string to your Marten database
                options.Connection(postgresOptions.Wallet.ConnectionString);

                options.DatabaseSchemaName = postgresOptions.Wallet.DatabaseSchemaName;

                // Register event types so the async daemon can always deserialize them
                // options.Events.AddEventType<UserRegistered>();
                // options.Events.AddEventType<UserEmailChanged>();

                // Read model, projected in the same transaction as the event append.
                // Later: ProjectionLifecycle.Async + .AddAsyncDaemon(DaemonMode.HotCold)
                options.Projections.Add<WalletReadModelProjection>(ProjectionLifecycle.Inline);
            })
            .UseLightweightSessions()
            .IntegrateWithWolverine(options =>
            {
                // The main Wolverine database remains the shared Messaging database.
                options.MainConnectionString = postgresOptions.Messaging.ConnectionString;
            }) // outbox + transactional middleware
            .ApplyAllDatabaseChangesOnStartup();

        return services;
    }
}