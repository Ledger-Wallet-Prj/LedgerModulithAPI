using BuildingBlocks.Authorization;
using BuildingBlocks.Core.Model;
using Microsoft.AspNetCore.Identity;

namespace Identity.Identity.Models;

public sealed class User : IdentityUser<Guid>, IVersion
{
    public required string FirstName { get; set; }
    public required string LastName { get; set; }
    
    
    /// <summary>Associated primary wallet stream GUID. Null until a wallet is provisioned.</summary>
    public Guid? WalletId { get; set; }

    /// <summary>Identity verification level. Defaults to Unverified on registration.</summary>
    public KycTier KycTier { get; set; } = KycTier.Unverified;

    /// <summary>Whether the user is globally banned.</summary>
    public bool IsBlacklisted { get; set; }

    /// <summary>Baseline risk score. Re-evaluated at login.</summary>
    public RiskScoreLevel RiskScore { get; set; } = RiskScoreLevel.Low;

    public ICollection<UserDevice> Devices { get; set; } = new List<UserDevice>();
    
    public long Version { get; set; }
}