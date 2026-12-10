namespace BuildingBlocks.Core.Events.SagaContracts;

// ===========================================================================
// Wallet module - commands

/// <summary>
/// Debits <paramref name="Amount"/> from the sender wallet after verifying ownership by <paramref name="SenderUserId"/>.
/// Answered with <see cref="SenderWalletDebited"/> or <see cref="SenderDebitFailed"/>.
/// Rejected with <c>OPERATION_CANCELLED</c> if the wallet already fenced this transaction (see <see cref="GetWalletOperationStatus"/>).
/// </summary>
public sealed record DebitSenderWallet(
    Guid SagaId,
    Guid TransactionId,
    Guid SenderWalletId,
    Guid ReceiverWalletId,
    Guid SenderUserId,
    decimal Amount,
    string Currency,
    string Note,
    DateTimeOffset DebitedAt);

/// <summary>
/// Credits <paramref name="Amount"/> to the receiver wallet after the sender debit succeeds.
/// Answered with <see cref="ReceiverWalletCredited"/> or <see cref="ReceiverCreditFailed"/>.
/// Rejected with <c>OPERATION_CANCELLED</c> if the wallet already fenced this transaction.
/// </summary>
public sealed record CreditReceiverWallet(
    Guid SagaId,
    Guid TransactionId,
    Guid ReceiverWalletId,
    Guid SenderWalletId,
    decimal Amount,
    string Currency,
    string Note,
    DateTimeOffset CreditedAt);

/// <summary>
/// Refunds <paramref name="Amount"/> to the sender wallet when a post-debit failure or timeout occurs.
/// Idempotent by <paramref name="TransactionId"/>. Answered with <see cref="SenderWalletRefunded"/>
/// (also when the refund was already applied) or <see cref="SenderWalletRefundFailed"/>.
/// </summary>
public sealed record RefundSenderWallet(
    Guid SagaId,
    Guid TransactionId,
    Guid SenderWalletId,
    decimal Amount,
    string Currency,
    string Reason,
    DateTimeOffset RefundedAt);


// ===========================================================================
// Wallet module - saga replies
public sealed record SenderWalletDebited(Guid SagaId);
public sealed record SenderDebitFailed(Guid SagaId, string ReasonCode, string Reason);

public sealed record ReceiverWalletCredited(Guid SagaId);
public sealed record ReceiverCreditFailed(Guid SagaId, string ReasonCode, string Reason);


public enum WalletOperationKind
{
    Debit,
    Credit,
    Refund
}

public enum WalletOperationStatus
{
    Unknown,   // Cannot establish the result yet
    NotFound,  // Operation is definitively absent: the wallet FENCES the transaction, so a late command is rejected
    Applied,   // Operation was committed
    Rejected   // Operation was definitively rejected
}

/// <summary>
/// Asks a wallet whether an operation was applied. For <see cref="WalletOperationKind.Debit"/> and
/// <see cref="WalletOperationKind.Credit"/> a <see cref="WalletOperationStatus.NotFound"/> answer is only given
/// after the wallet has recorded a fence for the transaction, so a command still in flight can never apply later.
/// </summary>
public sealed record GetWalletOperationStatus(
    Guid SagaId,
    Guid TransactionId,
    Guid WalletId,
    WalletOperationKind Operation);

public sealed record WalletOperationStatusResult(
    Guid SagaId,
    Guid TransactionId,
    Guid WalletId,
    WalletOperationKind Operation,
    WalletOperationStatus Status,
    string? ReasonCode = null,
    string? Reason = null);

public sealed record SenderWalletRefunded(
    Guid SagaId,
    Guid TransactionId,
    Guid WalletId,
    decimal Amount,
    string Currency);

public sealed record SenderWalletRefundFailed(
    Guid SagaId,
    Guid TransactionId,
    Guid WalletId,
    string ReasonCode,
    string Reason);