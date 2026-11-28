using System.Reflection;
using BuildingBlocks.EFCore;
using BuildingBlocks.Web;
using JasperFx;
using JasperFx.Core;
using JasperFx.Resources;
using Marten.Exceptions;
using Microsoft.AspNetCore.Builder;
using Npgsql;
using Wolverine;
using Wolverine.EntityFrameworkCore;
using Wolverine.ErrorHandling;
using Wolverine.FluentValidation;
using Wolverine.Postgresql;

namespace BuildingBlocks.Messaging;

public static class WolverineExtensions
{
    public static WebApplicationBuilder AddSharedWolverine(this WebApplicationBuilder builder,
        Action<WolverineOptions> configureModules,
        params Assembly[] moduleAssemblies)
    {
        PostgresOptions postgresOptions = builder.Configuration.GetOptions<PostgresOptions>(nameof(PostgresOptions));

        builder.Host.UseWolverine(opts =>
        {
            foreach (Assembly assembly in moduleAssemblies)
                opts.Discovery.IncludeAssembly(assembly);

            opts.UseRuntimeCompilation();

            // One shared main Wolverine message store.
            opts.Durability.MessageStorageSchemaName = postgresOptions.Messaging.DatabaseSchemaName;
            opts.PersistMessagesWithPostgresql(postgresOptions.Messaging.ConnectionString);

            // Module-specific Wolverine stores
            configureModules(opts);

            opts.UseEntityFrameworkCoreTransactions();

            // Optimize Wolverine for usage as *only* a mediator
            // no durable inbox/outbox, no Wolverine tables in any module database.
            // No cross-module messaging yet.
            // opts.Durability.Mode = DurabilityMode.MediatorOnly;

            opts.Policies.UseDurableLocalQueues();
            // Handlers that touch IDocumentSession get SaveChanges + outbox flush automatically
            opts.Policies.AutoApplyTransactions();

            // Optimistic-concurrency clashes on event streams: just retry
            opts.Policies.OnException<ConcurrencyException>().RetryTimes(3);
            opts.Policies.OnException<NpgsqlException>()
                .RetryWithCooldown(50.Milliseconds(), 100.Milliseconds(), 250.Milliseconds());
            opts.Policies.OnException<ExistingStreamIdCollisionException>().Discard();

            // Automatically provisions Wolverine database resources and schemas
            // for the configured message stores when the application starts.
            opts.Services.AddResourceSetupOnStartup();
            
            opts.UseFluentValidation(RegistrationBehavior.ExplicitRegistration);
        });

        return builder;
    }
}