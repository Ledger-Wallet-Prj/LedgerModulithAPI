namespace Transaction.Transaction.Models.Write;

// Stream key: Guid TransactionId

public record TransactionInitiated(
    Guid TransactionId,
    TransactionType Type,
    Guid SourceWalletId,
    Guid DestinationWalletId,
    Guid InitiatorUserId,
    Guid? OutletId,
    decimal Amount,
    decimal ServiceFee,
    string Currency,
    string IdempotencyKey,
    string? Reference,
    string? Note,
    DateTimeOffset At);

public record TransactionLimitsChecked(Guid TransactionId, int KycLevel, DateTimeOffset At);

public record SourceFundsReserved(Guid TransactionId, DateTimeOffset At);

public record DestinationCredited(Guid TransactionId, Guid WalletId, DateTimeOffset At);

public record FeeCollected(Guid TransactionId, decimal Amount, Guid FeeWalletId, DateTimeOffset At);

public record TransactionCompleted(Guid TransactionId, DateTimeOffset At);

public record TransactionFailed(Guid TransactionId, string ReasonCode, string Reason, DateTimeOffset At);

public record TransactionReversalRequested(Guid TransactionId, string Reason, Guid? ByUserId, DateTimeOffset At);

public record TransactionReversed(Guid TransactionId, Guid ReversalTransactionId, DateTimeOffset At);

public record TransactionExpired(Guid TransactionId, DateTimeOffset At);

public record RefundIssued(Guid TransactionId, Guid RefundTransactionId, decimal Amount, DateTimeOffset At);