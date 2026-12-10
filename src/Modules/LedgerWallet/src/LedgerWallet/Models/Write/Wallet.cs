using BuildingBlocks.Core.Events.SagaContracts;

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

    public decimal Balance { get; set; } // ledger balance
    
    // todo: add to dedicated operation ledger or durable idempotency records
    public HashSet<Guid> DebitedTransactions { get; set; } = new();
    public HashSet<Guid> CreditedTransactions { get; set; } = new();
    public HashSet<Guid> RefundedTransactions { get; set; } = new();
    public Dictionary<Guid, decimal> DebitedAmounts { get; set; } = new();
    public Dictionary<Guid, decimal> CreditedAmounts { get; set; } = new();
    
    // Fences: reconciliation told a saga "this operation never happened", so it must never be applied later.
    public HashSet<Guid> CancelledDebits { get; set; } = new();
    public HashSet<Guid> CancelledCredits { get; set; } = new();
    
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
        Balance = @walletOpened.Balance,
        Status = WalletStatus.Active,
        OpenedAt = @walletOpened.OpenedAt
    };

    
    public void Apply(WalletRenamed @walletRenamed) => Name = @walletRenamed.NewName;
    
    public void Apply(WalletSetAsDefault _) => IsDefault = true;
    
    public void Apply(WalletFrozen _) => Status = WalletStatus.Frozen;
    public void Apply(WalletUnfrozen _) => Status = WalletStatus.Active;
    public void Apply(WalletClosed _) => Status = WalletStatus.Closed;
    public void Apply(WalletLimitPolicyChanged @event) => KycLevel = @event.KycLevel;
    
    
    public void Apply(WalletCredited @walletCredited)
    {
        Balance += @walletCredited.Amount;
        
        CreditedTransactions.Add(@walletCredited.TransactionId);
        CreditedAmounts[@walletCredited.TransactionId] = @walletCredited.Amount;
    }

    public void Apply(WalletDebited @walletDebited)
    {
        Balance -= @walletDebited.Amount;

        DebitedTransactions.Add(@walletDebited.TransactionId);
        DebitedAmounts[@walletDebited.TransactionId] = @walletDebited.Amount;
    }

    public void Apply(WalletDebitRefunded @walletDebitRefunded)
    {
        Balance += @walletDebitRefunded.Amount;
        RefundedTransactions.Add(@walletDebitRefunded.TransactionId);
    }
    
    public void Apply(WalletOperationCancelled @cancelled)
    {
        switch (@cancelled.Kind)
        {
            case WalletOperationKind.Debit:
                CancelledDebits.Add(@cancelled.TransactionId);
                break;
            case WalletOperationKind.Credit:
                CancelledCredits.Add(@cancelled.TransactionId);
                break;
        }
    }
 
    public bool IsClosed => Status == WalletStatus.Closed;
    public bool IsActive => Status == WalletStatus.Active;
    public bool IsUserRenamable => Type is WalletType.Personal or WalletType.Savings or WalletType.Business;
    public bool IsOwnedBy(Guid userId) => OwnerUserId == userId;
}