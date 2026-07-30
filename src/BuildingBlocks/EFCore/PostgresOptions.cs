namespace BuildingBlocks.EFCore;

public class PostgresOptions
{
    public Dictionary<string, string> ConnectionString { get; set; } = new();
}