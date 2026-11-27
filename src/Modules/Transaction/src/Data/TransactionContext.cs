using System.Reflection;
using BuildingBlocks.EFCore;
using Microsoft.EntityFrameworkCore;

namespace Transaction.Data;

/// <summary>
/// EF Core database context for the Transaction module.
/// </summary>
public sealed class TransactionContext(DbContextOptions<TransactionContext> options) : AppDbContextBase(options)
{
    // public DbSet<TransactionEntity> Transaction => Set<TransactionEntity>();
    
    /// <summary>
    /// Applies all EF Core entity configurations defined in this assembly.
    /// </summary>
    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
        base.OnModelCreating(builder);
    }
}