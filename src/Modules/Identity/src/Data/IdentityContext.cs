using System.Reflection;
using BuildingBlocks.EFCore;
using BuildingBlocks.Web;
using Identity.Identity.Models;
using Microsoft.EntityFrameworkCore;

namespace Identity.Data;

/// <summary>
/// EF Core database context for the Identity module.
/// </summary>
public class IdentityContext : AppDbContextBase
{
    public IdentityContext(DbContextOptions<IdentityContext> options, ICurrentUserProvider? currentUserProvider = null)
        : base(options, currentUserProvider)
    {
    }

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Merchant> Merchants => Set<Merchant>();
    public DbSet<Agent> Agents => Set<Agent>();

    /// <summary>
    /// Applies all EF Core entity configurations defined in this assembly.
    /// </summary>
    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
        base.OnModelCreating(builder);
    }
}