using System.Reflection;
using BuildingBlocks.EFCore;
using BuildingBlocks.Web;
using Microsoft.EntityFrameworkCore;

namespace Transaction.Data;

/// <summary>
/// EF Core database context for the Transaction module.
/// </summary>
public sealed class TransactionContext : AppDbContextBase
{
    public TransactionContext(DbContextOptions<TransactionContext> options, ICurrentUserProvider? currentUserProvider = null) 
        : base(options, currentUserProvider)
    {
    }
    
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