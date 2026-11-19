using BuildingBlocks.Core.Model;

namespace Identity.Identity.Models;

public sealed class Agent : UserProfile
{
    public string AgentTag { get; set; } = string.Empty;

    public string AgentName { get; set; } = string.Empty;

    public AgentTier Tier { get; set; }

    public AgentStatus Status { get; set; } = AgentStatus.Active;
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
    Active,
    Suspended,
    Closed
}
