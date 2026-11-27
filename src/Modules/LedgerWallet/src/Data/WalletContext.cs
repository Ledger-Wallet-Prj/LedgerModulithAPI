using System.Reflection;
using BuildingBlocks.EFCore;
using Microsoft.EntityFrameworkCore;

namespace LedgerWallet.Data;

/// <summary>
/// EF Core database context for the Wallet module.
/// </summary>
public sealed class WalletContext(DbContextOptions<WalletContext> options) : AppDbContextBase(options)
{
    // public DbSet<WalletEntity> Wallet => Set<WalletEntity>();
    
    /// <summary>
    /// Applies all EF Core entity configurations defined in this assembly.
    /// </summary>
    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
        base.OnModelCreating(builder);
    }
}