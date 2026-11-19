using BuildingBlocks.Core.Model;

namespace Identity.Identity.Models;

public class Customer : UserProfile
{
    public CustomerStatus Status { get; set; } = CustomerStatus.Active;

    public decimal RewardPoints { get; set; }
}

public enum CustomerStatus
{
    Active,
    Suspended,
    Closed
}