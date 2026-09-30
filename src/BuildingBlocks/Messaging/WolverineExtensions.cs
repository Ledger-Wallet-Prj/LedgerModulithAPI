using System.Reflection;
using JasperFx;
using JasperFx.Core;
using Microsoft.AspNetCore.Builder;
using Npgsql;
using Wolverine;
using Wolverine.ErrorHandling;

namespace BuildingBlocks.Messaging;

public static class WolverineExtensions
{
    public static WebApplicationBuilder AddSharedWolverine(this WebApplicationBuilder builder,
        params Assembly[] moduleAssemblies)
    {
        builder.Host.UseWolverine(opts =>
        {
            foreach (Assembly assembly in moduleAssemblies)
                opts.Discovery.IncludeAssembly(assembly);

            opts.UseRuntimeCompilation();
            
            // Optimize Wolverine for usage as *only* a mediator
            // no durable inbox/outbox, no Wolverine tables in any module database.
            // No cross-module messaging yet.
            opts.Durability.Mode = DurabilityMode.MediatorOnly;

            // Handlers that touch IDocumentSession get SaveChanges + outbox flush automatically
            opts.Policies.AutoApplyTransactions();
            
            // Optimistic-concurrency clashes on event streams: just retry
            opts.Policies.OnException<ConcurrencyException>().RetryTimes(3);
            opts.Policies.OnException<NpgsqlException>()
                .RetryWithCooldown(50.Milliseconds(), 100.Milliseconds(), 250.Milliseconds());
        });

        return builder;
    }
}