using BuildingBlocks.Core.Model;
using BuildingBlocks.Web;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage;

namespace BuildingBlocks.EFCore;

public abstract class AppDbContextBase : DbContext, IDbContext
{
    private readonly ICurrentUserProvider? _currentUserProvider;


    protected AppDbContextBase(DbContextOptions options, ICurrentUserProvider? currentUserProvider = null) :
        base(options)
    {
        _currentUserProvider = currentUserProvider;
    }

    protected override void OnModelCreating(ModelBuilder builder)
    { }

    /// <summary>
    /// Creates an execution strategy that automatically retries transient database failures.
    /// </summary>
    public IExecutionStrategy CreateExecutionStrategy() => Database.CreateExecutionStrategy();
    
    /// <summary>
    /// Saves all pending changes to the database.
    /// Automatically updates audit fields and retries once when an optimistic concurrency conflict occurs.
    /// </summary>
    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // Populate audit information before saving.
        OnBeforeSaving();
        try
        {
            return await base.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            // Resolve optimistic concurrency conflicts by refreshing the original values from the database.
            foreach (EntityEntry entry in ex.Entries)
            {
                PropertyValues? databaseValues = await entry.GetDatabaseValuesAsync(cancellationToken);

                if (databaseValues == null)
                {
                    // _logger.LogError("The record no longer exists in the database, The record has been deleted by another user.");
                    throw;
                }

                // Refresh the original values to bypass next concurrency check
                entry.OriginalValues.SetValues(databaseValues);
            }
            
            // Retry the save operation once.
            return await base.SaveChangesAsync(cancellationToken);
        }
    }
    
    private void OnBeforeSaving()
    {
        foreach (var entry in ChangeTracker.Entries())
        {
            // Ignore entities that do not support auditing.
            if (entry.Entity is not IAuditableEntity auditable)
                continue; 

            Guid userId = _currentUserProvider?.GetCurrentUserId() ?? Guid.Empty;

            switch (entry.State)
            {
                case EntityState.Added:
                    auditable.CreatedBy = userId;
                    auditable.CreatedAt = DateTime.Now;
                    break;

                case EntityState.Modified:
                    auditable.LastModifiedBy = userId;
                    auditable.LastModified = DateTime.Now;
                    auditable.Version++;
                    break;

                case EntityState.Deleted:
                    entry.State = EntityState.Modified;         // Convert physical delete into soft delete.
                    auditable.LastModifiedBy = userId;
                    auditable.LastModified = DateTime.Now;
                    auditable.IsDeleted = true;
                    auditable.Version++;
                    break;
            }
        }
    }
    

}