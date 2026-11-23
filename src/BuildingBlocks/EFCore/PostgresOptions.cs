namespace BuildingBlocks.EFCore;

/// <summary>
/// Represents one PostgreSQL database configuration.
/// </summary>
public sealed class PostgresDatabaseOptions
{
    public string ConnectionString { get; set; } = string.Empty;

    public string DatabaseSchemaName { get; set; } = string.Empty;
}

/// <summary>
/// Represents the whole PostgreSQL configuration.
/// </summary>
public sealed class PostgresOptions
{
    public PostgresDatabaseOptions Messaging { get; set; } = new();
    
    public PostgresDatabaseOptions Identity { get; set; } = new();

    public PostgresDatabaseOptions Wallet { get; set; } = new();
    
    public PostgresDatabaseOptions Transaction { get; set; } = new();
    
    public PostgresDatabaseOptions Ledger { get; set; } = new();
}