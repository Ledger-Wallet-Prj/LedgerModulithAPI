namespace Wallet.Wallet.Models.Write;

// Stream key: Guid WalletId

// Wallet Creation
public sealed record WalletOpened(
    Guid WalletId,
    Guid OwnerUserId,
    Guid? OwnerMerchantId,
    WalletType Type,
    string Currency,
    string Name,
    bool IsDefault,
    DateTimeOffset OpenedAt);

public sealed record WalletRenamed(Guid WalletId, string NewName);

public sealed record WalletSetAsDefault(Guid WalletId);

// money in
public sealed record WalletCredited(
    Guid WalletId,
    Guid TransactionId,
    Guid LegId,
    long Amount,
    Guid? CounterpartyWalletId,
    string Reason,
    long BalanceAfter,
    DateTimeOffset CreditedAt);

// money out
public sealed record WalletDebited(
    Guid WalletId,
    Guid TransactionId,
    Guid LegId,
    long Amount,
    Guid? CounterpartyWalletId,
    string Reason,
    long BalanceAfter,
    DateTimeOffset DebitedAt);

// lifecycle / compliance
public sealed record WalletFrozen(Guid WalletId, string Reason, Guid? ByUserId, DateTimeOffset At);

public sealed record WalletUnfrozen(Guid WalletId, Guid? ByUserId, DateTimeOffset At);

public sealed record WalletClosed(Guid WalletId, DateTimeOffset At);

public sealed record WalletLimitPolicyChanged(Guid WalletId, int KycLevel, DateTimeOffset At);