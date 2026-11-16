using BuildingBlocks.Core.Model;

namespace Identity.Identity.Models;

public sealed class Agent : IConcurrencyEntity, ICreatedEntity, IModifiedEntity
{
    public Guid Id { get; set; }

    // One agent profile belongs to one customer
    // public Guid CustomerId { get; set; }
    // public Customer Customer { get; set; } = null!;

    public string AgentTag { get; set; } = string.Empty;
    public string AgentName { get; set; } = string.Empty;
    public AgentTier Tier { get; set; }

    public AgentStatus Status { get; set; } = AgentStatus.Pending;

    public DateTimeOffset CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }

    public long Version { get; set; }
}

public enum AgentTier
{
    Basic,
    Silver,
    Gold,
    Platinum
}

public enum AgentStatus
{
    Pending,
    Active,
    Suspended,
    Rejected,
    Closed
}
