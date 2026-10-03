using BuildingBlocks.Core.Model;

namespace Wallet.Wallet.Models;

public class WalletEntity : IConcurrencyEntity, ICreatedEntity, IModifiedEntity
{
    public Guid Id { get; set; }

    /// <summary>From Identity.Contracts. Null for system wallets.</summary>
    public Guid? CustomerId { get; set; }

    public string Currency { get; set; } = WalletDefaults.Currency;

    public WalletType WalletType { get; set; }
    
    public WalletStatus Status { get; set; }
    
    public WalletTier Tier { get; set; }

    /// <summary>Linked once the Ledger confirms the account is open.</summary>
    public Guid? LedgerAccountId { get; set; }

    public Guid? HoldLedgerAccountId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }

    public long Version { get; set; } // concurrency token
}

public enum WalletType
{
    Personal,
    Merchant,
    AgentFloat,
    System
}

public enum WalletStatus
{
    PendingActivation,
    Active,
    Frozen,
    Closed
}

public enum WalletTier
{
    Basic,
    Verified,
    Premium
}

public static class WalletDefaults
{
    public const string Currency = "NPR";
}