// using System.Reflection;
// using BuildingBlocks.EFCore;
// using BuildingBlocks.Web;
// using Microsoft.EntityFrameworkCore;
// using Wallet.Wallet.Models;
//
// namespace Wallet.Data;
//
// /// <summary>
// /// EF Core database context for the Wallet module.
// /// </summary>
// public sealed class WalletContext : AppDbContextBase
// {
//     public WalletContext(DbContextOptions<WalletContext> options, ICurrentUserProvider? currentUserProvider = null)
//         : base(options, currentUserProvider)
//     {
//     }
//     
//     public DbSet<WalletEntity> Wallets => Set<WalletEntity>();
//     
//     /// <summary>
//     /// Applies all EF Core entity configurations defined in this assembly.
//     /// </summary>
//     protected override void OnModelCreating(ModelBuilder builder)
//     {
//         builder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
//         base.OnModelCreating(builder);
//     }
// }