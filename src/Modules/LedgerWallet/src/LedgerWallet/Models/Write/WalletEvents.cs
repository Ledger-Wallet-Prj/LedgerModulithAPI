using BuildingBlocks.Core.Events.SagaContracts;

namespace LedgerWallet.LedgerWallet.Models.Write;

// Stream key: Guid WalletId

// Wallet Creation
public sealed record WalletOpened(
    Guid WalletId,
    Guid OwnerUserId,
    WalletType Type,
    string Currency,
    string Name,
    bool IsDefault,
    decimal Balance,
    DateTimeOffset OpenedAt);

public sealed record WalletRenamed(Guid WalletId, string NewName);

public sealed record WalletSetAsDefault(Guid WalletId);

// money in
public sealed record WalletCredited(
    Guid WalletId,
    Guid SenderWalletId,
    Guid TransactionId,
    decimal Amount,
    DateTimeOffset CreditedAt);

// money out
public sealed record WalletDebited(
    Guid WalletId,
    Guid ReceiverWalletId,
    Guid TransactionId,
    decimal Amount,
    DateTimeOffset DebitedAt);

public sealed record WalletDebitRefunded(
    Guid WalletId,
    Guid TransactionId,
    decimal Amount,
    string Reason,
    DateTimeOffset RefundedAt);

// Fence written when reconciliation reports a debit/credit as NotFound: a late command for this transaction is rejected.
// Register this event with the wallet store's event types if you register them explicitly.
public sealed record WalletOperationCancelled(
    Guid WalletId,
    Guid TransactionId,
    WalletOperationKind Kind,
    DateTimeOffset At);

// lifecycle / compliance
public sealed record WalletFrozen(Guid WalletId, string Reason, Guid? ByUserId, DateTimeOffset At);

public sealed record WalletUnfrozen(Guid WalletId, Guid? ByUserId, DateTimeOffset At);

public sealed record WalletClosed(Guid WalletId, DateTimeOffset At);

public sealed record WalletLimitPolicyChanged(Guid WalletId, int KycLevel, DateTimeOffset At);