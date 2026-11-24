using BuildingBlocks.EFCore;
using BuildingBlocks.Web;
using JasperFx.Events.Projections;
using Marten;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Wallet.Wallet;
using Wallet.Wallet.Models.Projections;
using Wallet.Wallet.Models.Read;
using Wallet.Wallet.Models.Write;
using Wolverine.Marten;
using WalletAggregate = Wallet.Wallet.Models.Write.Wallet;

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
                options.Events.AddEventType<WalletOpened>();
                options.Events.AddEventType<WalletRenamed>();
                options.Events.AddEventType<WalletSetAsDefault>();
                options.Events.AddEventType<WalletCredited>();
                options.Events.AddEventType<WalletDebited>();
                options.Events.AddEventType<WalletFrozen>();
                options.Events.AddEventType<WalletUnfrozen>();
                options.Events.AddEventType<WalletClosed>();
                options.Events.AddEventType<WalletLimitPolicyChanged>();

                // WRITE SIDE: persisted aggregate snapshot, updated in the same transaction as append.
                // FetchForWriting then loads one document (+ any newer events) instead of replaying the whole stream.
                options.Projections.Snapshot<WalletAggregate>(SnapshotLifecycle.Inline);

                // Read model, projected in the same transaction as the event append.
                // Later: ProjectionLifecycle.Async + .AddAsyncDaemon(DaemonMode.HotCold)
                options.Projections.Add<WalletReadModelProjection>(ProjectionLifecycle.Inline);
                
                // Read-model query performance
                options.Schema.For<WalletReadModel>().Index(x => x.OwnerUserId);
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