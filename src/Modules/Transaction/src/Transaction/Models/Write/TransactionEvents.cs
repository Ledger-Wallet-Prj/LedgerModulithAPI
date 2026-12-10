namespace Transaction.Transaction.Models.Write;

// Stream key: Guid TransactionId

public record TransactionInitiated(
    Guid TransactionId,
    TransactionType Type,
    Guid SenderWalletId,
    Guid ReceiverWalletId,
    Guid SenderUserId,
    decimal Amount,
    string Currency,
    string IdempotencyKey,
    string? Note,
    DateTimeOffset At);

// public record TransactionLimitsChecked(Guid TransactionId, int KycLevel, DateTimeOffset At);

// public record SourceFundsReserved(Guid TransactionId, DateTimeOffset At);

// public record DestinationCredited(Guid TransactionId, Guid WalletId, DateTimeOffset At);


public record TransactionCompleted(Guid TransactionId, DateTimeOffset At);

public record TransactionFailed(Guid TransactionId, string ReasonCode, string Reason, DateTimeOffset At);
public record TransactionExpired(Guid TransactionId, DateTimeOffset At);

public record TransactionReversalRequested(Guid TransactionId, string Reason, Guid? ByUserId, DateTimeOffset At);
public record TransactionReversed(Guid TransactionId, Guid ReversalTransactionId, DateTimeOffset At);
public record RefundIssued(Guid TransactionId, decimal Amount, DateTimeOffset At);

// Reconciliation or refund could not be resolved automatically; money may be held. An operator must resolve it.
public record TransactionRequiresManualReview(Guid TransactionId, string Reason, DateTimeOffset At);