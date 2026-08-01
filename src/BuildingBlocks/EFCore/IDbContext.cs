using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace BuildingBlocks.EFCore;

public interface IDbContext
{
    // DbSet<TEntity> Set<TEntity>() where TEntity : class;
    IExecutionStrategy CreateExecutionStrategy();
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    
    // Task BeginTransactionAsync(CancellationToken cancellationToken = default);
    // Task CommitTransactionAsync(CancellationToken cancellationToken = default);
    // Task RollbackTransactionAsync(CancellationToken cancellationToken = default);
    // Task ExecuteTransactionalAsync(CancellationToken cancellationToken = default);
}