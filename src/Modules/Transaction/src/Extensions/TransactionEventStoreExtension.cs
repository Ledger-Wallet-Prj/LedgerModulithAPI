using BuildingBlocks.EFCore;
using BuildingBlocks.Web;
using JasperFx.Events.Projections;
using Marten;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Transaction.Transaction;
using Transaction.Transaction.Models.Projections;
using Transaction.Transaction.Models.Read;
using Transaction.Transaction.Models.Write;
using Wolverine.Marten;

namespace Transaction.Extensions;

public static class TransactionEventStoreExtension
{
    public static IServiceCollection AddTransactionEventStore(this IServiceCollection services, IConfiguration configuration)
    {
        PostgresOptions postgresOptions = configuration.GetOptions<PostgresOptions>(nameof(PostgresOptions));

        services.AddMartenStore<ITransactionStore>(options =>
            {
                // Establish the connection string to Marten database
                options.Connection(postgresOptions.Transaction.ConnectionString);
                options.DatabaseSchemaName = postgresOptions.Transaction.DatabaseSchemaName;

                // Register event types so the async daemon can always deserialize them
                options.Events.AddEventType<TransactionInitiated>();
                // options.Events.AddEventType<TransactionLimitsChecked>();
                // options.Events.AddEventType<SourceFundsReserved>();
                // options.Events.AddEventType<DestinationCredited>();
                // options.Events.AddEventType<FeeCollected>();
                options.Events.AddEventType<TransactionCompleted>();
                options.Events.AddEventType<TransactionFailed>();
                options.Events.AddEventType<TransactionReversalRequested>();
                options.Events.AddEventType<TransactionReversed>();
                options.Events.AddEventType<TransactionExpired>();
                options.Events.AddEventType<RefundIssued>();

                options.Projections.Snapshot<PaymentTransaction>(SnapshotLifecycle.Inline);
                
                // Read model, projected in the same transaction as the event append.
                // Later: ProjectionLifecycle.Async + .AddAsyncDaemon(DaemonMode.HotCold)
                options.Projections.Add<TransactionReadProjection>(ProjectionLifecycle.Inline);

                options.Schema.For<TransactionReadModel>()
                    .Index(x => x.Id)
                    .Index(x => x.SenderUserId);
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