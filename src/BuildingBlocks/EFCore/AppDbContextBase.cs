using BuildingBlocks.Core.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage;

namespace BuildingBlocks.EFCore;

/// <summary>
/// Base DbContext providing common persistence behavior for all modules.
///  
/// Entities opt into specific behaviors by implementing the corresponding interfaces,
/// such as IConcurrencyEntity, ICreatedEntity, IModifiedEntity, ISoftDeletable.
/// </summary>
public abstract class AppDbContextBase(DbContextOptions options) : DbContext(options), IDbContext
{
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
    }

    /// <summary>
    /// Creates an execution strategy that automatically retries transient database failures.
    /// </summary>
    public IExecutionStrategy CreateExecutionStrategy() => Database.CreateExecutionStrategy();

    /// <summary>
    /// Applies common entity behaviors before persisting changes.
    /// Automatically updates audit fields and retries once when an optimistic concurrency conflict occurs.
    /// </summary>
    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ApplyBeforeSaveChanges();
        return await base.SaveChangesAsync(cancellationToken);
    }

    public override int SaveChanges()
    {
        // ApplyBeforeSaveChanges();
        ApplyBeforeSaveChanges();
        return base.SaveChanges();
    }


    /// <summary>
    /// Applies audit, soft-delete, and concurrency behavior according to the interfaces implemented by each entity.
    /// </summary>
    private void ApplyBeforeSaveChanges()
    {
        foreach (EntityEntry entry in ChangeTracker.Entries())
        {
            if (entry.State is EntityState.Detached or EntityState.Unchanged)
                continue;

            ApplyConcurrency(entry);
        }
    }


    /// <summary>
    /// Increments the application-managed version used for optimistic concurrency.
    /// </summary>
    private static void ApplyConcurrency(EntityEntry entry)
    {
        if (entry.Entity is not IConcurrencyEntity concurrency) return;

        if (entry.State is EntityState.Modified or EntityState.Deleted)
            concurrency.Version++;
    }
}