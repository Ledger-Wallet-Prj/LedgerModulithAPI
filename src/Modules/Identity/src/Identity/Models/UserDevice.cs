using BuildingBlocks.Core.Model;

namespace Identity.Identity.Models;

/// <summary>A device seen or bound for a user; source of truth for is_trusted_device.</summary>
public sealed class UserDevice : IVersion
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public User? User { get; set; }

    /// <summary>Hardware fingerprint sent by the client, e.g. dev_99a812b.</summary>
    public required string DeviceId { get; set; }
    public bool IsTrusted { get; set; }
    public DateTime FirstSeenAt { get; set; } = DateTime.UtcNow;
    public DateTime? TrustedAt { get; set; }

    public long Version { get; set; }
}