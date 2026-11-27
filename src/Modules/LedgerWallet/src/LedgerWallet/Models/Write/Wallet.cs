namespace LedgerWallet.LedgerWallet.Models.Write;

public sealed class Wallet
{
    public Guid Id { get; set; }
    public Guid OwnerUserId { get; set; }
    public WalletType Type { get; set; }
    public string Currency { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public WalletStatus Status { get; set; }
    public bool IsDefault { get; set; }
    public int KycLevel { get; set; }

    public long Balance { get; set; } // ledger balance
    
    public DateTimeOffset OpenedAt { get; set; }
    public int Version { get; set; }
    
    
    // Aggregates
    public static Wallet Create(WalletOpened @walletOpened) => new()
    {
        Id = @walletOpened.WalletId,
        OwnerUserId = @walletOpened.OwnerUserId,
        Type = @walletOpened.Type,
        Currency = @walletOpened.Currency,
        Name = @walletOpened.Name,
        IsDefault = @walletOpened.IsDefault,
        Status = WalletStatus.Active,
        OpenedAt = @walletOpened.OpenedAt
    };

    
    public void Apply(WalletRenamed @walletRenamed) => Name = @walletRenamed.NewName;
    
    public void Apply(WalletSetAsDefault _) => IsDefault = true;
    
    public void Apply(WalletFrozen _) => Status = WalletStatus.Frozen;
    public void Apply(WalletUnfrozen _) => Status = WalletStatus.Active;
    public void Apply(WalletClosed _) => Status = WalletStatus.Closed;
    public void Apply(WalletLimitPolicyChanged @event) => KycLevel = @event.KycLevel;
    
    public void Apply(WalletCredited @walletCredited) => Balance = @walletCredited.BalanceAfter;
    public void Apply(WalletDebited @walletDebited) => Balance = @walletDebited.BalanceAfter;
 
    public bool IsClosed => Status == WalletStatus.Closed;
    public bool IsUserRenamable => Type is WalletType.Personal or WalletType.Savings or WalletType.Business;
    public bool IsOwnedBy(Guid userId) => OwnerUserId == userId;
}