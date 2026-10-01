using BuildingBlocks.Core.Model;
using BuildingBlocks.Web;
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
public abstract class AppDbContextBase : DbContext, IDbContext
{
    private readonly ICurrentUserProvider? _currentUserProvider;

    protected AppDbContextBase(DbContextOptions options, ICurrentUserProvider? currentUserProvider = null) :
        base(options)
    {
        _currentUserProvider = currentUserProvider;
    }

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
        ApplyBeforeSaveChanges();
        return base.SaveChanges();
    }

    /// <summary>
    /// Applies audit, soft-delete, and concurrency behavior according to the interfaces implemented by each entity.
    /// </summary>
    private void ApplyBeforeSaveChanges()
    {
        Guid? currentUserId = GetCurrentUserId();

        foreach (EntityEntry entry in ChangeTracker.Entries())
        {
            if (entry.State is EntityState.Detached or EntityState.Unchanged)
                continue;

            ApplyCreatedAudit(entry, currentUserId);
            ApplyModifiedAudit(entry, currentUserId);
            ApplySoftDelete(entry, currentUserId);
            ApplyConcurrency(entry);
        }
    }


    /// <summary>
    /// Sets creation metadata for newly added entities that support auditing.
    /// </summary>
    private void ApplyCreatedAudit(EntityEntry entry, Guid? currentUserId)
    {
        if (entry.State != EntityState.Added) return;

        if (entry.Entity is ICreatedEntity created)
        {
            created.CreatedAt = DateTimeOffset.UtcNow;
            created.CreatedBy = currentUserId;
        }
    }
    
    /// <summary>
    /// Updates modification metadata for changed entities that support auditing.
    /// </summary>
    private void ApplyModifiedAudit(EntityEntry entry, Guid? currentUserId)
    {
        if (entry.State != EntityState.Modified) return;

        if (entry.Entity is IModifiedEntity modified)
        {
            modified.UpdatedAt = DateTimeOffset.UtcNow;
            modified.UpdatedBy = currentUserId;
        }
    }


    /// <summary>
    /// Converts a physical delete into a soft delete when the entity supports it.
    /// </summary>
    private void ApplySoftDelete(EntityEntry entry, Guid? currentUserId)
    {
        if (entry.State != EntityState.Deleted) return;

        if (entry.Entity is not ISoftDeletable softDeletable) return;

        // Convert physical delete to soft delete.
        entry.State = EntityState.Modified;

        softDeletable.IsDeleted = true;
        softDeletable.DeletedAt = DateTimeOffset.UtcNow;
        softDeletable.DeletedBy = currentUserId;

        if (entry.Entity is IModifiedEntity modified)
        {
            modified.UpdatedAt = DateTimeOffset.UtcNow;
            modified.UpdatedBy = currentUserId;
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

    /// <summary>
    /// Gets the authenticated user's ID when available.
    /// Background processes may have no current user.
    /// </summary>
    private Guid? GetCurrentUserId() => _currentUserProvider?.GetCurrentUserId();
}