using BuildingBlocks.Core.Model;
using BuildingBlocks.Web;
using Microsoft.EntityFrameworkCore;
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
    {
    }

    public IExecutionStrategy CreateExecutionStrategy() => Database.CreateExecutionStrategy();


    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        OnBeforeSaving();
        try
        {
            return await base.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            foreach (var entry in ex.Entries)
            {
                var databaseValues = await entry.GetDatabaseValuesAsync(cancellationToken);

                if (databaseValues == null)
                {
                    // _logger.LogError("The record no longer exists in the database, The record has been deleted by another user.");
                    throw;
                }

                // Refresh the original values to bypass next concurrency check
                entry.OriginalValues.SetValues(databaseValues);
            }

            return await base.SaveChangesAsync(cancellationToken);
        }
    }
    
    private void OnBeforeSaving()
    {
        foreach (var entry in ChangeTracker.Entries())
        {
            if (entry.Entity is not IAuditableEntity auditable)
                continue; // not an auditable entity, skip instead of throwing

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
                    entry.State = EntityState.Modified;
                    auditable.LastModifiedBy = userId;
                    auditable.LastModified = DateTime.Now;
                    auditable.IsDeleted = true;
                    auditable.Version++;
                    break;
            }
        }
    }
    

}