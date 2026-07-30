using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Identity.Data;

public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<IdentityContext>
{
    public IdentityContext CreateDbContext(string[] args)
    {
        string connectionString =
            Environment.GetEnvironmentVariable("POSTGRES_IDENTITY_CONNECTION")
            ?? "Identity database not found!";

        DbContextOptionsBuilder<IdentityContext> optionsBuilder = new();

        optionsBuilder
            .UseNpgsql(connectionString)
            .UseSnakeCaseNamingConvention();

        return new IdentityContext(optionsBuilder.Options);
    }
}