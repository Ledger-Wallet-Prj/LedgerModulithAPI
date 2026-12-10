using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using JasperFx.Events.Projections;
using Marten;
using Wolverine.Marten;
using BuildingBlocks.EFCore;
using BuildingBlocks.Web;
using LedgerWallet.LedgerWallet;
using LedgerWallet.LedgerWallet.Models.Projections;
using LedgerWallet.LedgerWallet.Models.Read;
using LedgerWallet.LedgerWallet.Models.Write;

namespace LedgerWallet.Extensions;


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
                options.Events.AddEventType<WalletDebitRefunded>();
                options.Events.AddEventType<WalletFrozen>();
                options.Events.AddEventType<WalletUnfrozen>();
                options.Events.AddEventType<WalletClosed>();
                options.Events.AddEventType<WalletLimitPolicyChanged>();
                

                // WRITE SIDE: persisted aggregate snapshot, updated in the same transaction as append.
                // FetchForWriting then loads one document (+ any newer events) instead of replaying the whole stream.
                options.Projections.Snapshot<Wallet>(SnapshotLifecycle.Inline);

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