namespace Transaction.Transaction.Models.Write;

public sealed class PaymentTransaction
{
    public Guid Id { get; set; }

    public TransactionType Type { get; set; }

    public TransactionStatus Status { get; set; }

    // Sender Wallet
    public Guid SourceWalletId { get; set; }

    // Receiver Wallet
    public Guid DestinationWalletId { get; set; }

    // Sender UserId
    public Guid InitiatorUserId { get; set; }

    // Transaction Amount
    public decimal Amount { get; set; }

    // Service Charge applied to given transaction
    public decimal ServiceFee { get; set; }

    // Bank, Vendor, External Payment Service
    public Guid? OutletId { get; set; }

    public string Currency { get; set; } = null!;

    public string IdempotencyKey { get; set; } = null!;

    public string? Note { get; set; }

    public string? FailureReason { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? CompletedAt { get; set; }

    // Aggregates
    public static PaymentTransaction Create(TransactionInitiated @transactionInitiated) => new()
    {
        Id = @transactionInitiated.TransactionId,
        Type = @transactionInitiated.Type,
        Status = TransactionStatus.Initiated,
        SourceWalletId = @transactionInitiated.SourceWalletId,
        DestinationWalletId = @transactionInitiated.DestinationWalletId,
        InitiatorUserId = @transactionInitiated.InitiatorUserId,
        Amount = @transactionInitiated.Amount,
        ServiceFee = @transactionInitiated.ServiceFee,
        Currency = @transactionInitiated.Currency,
        IdempotencyKey = @transactionInitiated.IdempotencyKey,
        CreatedAt = @transactionInitiated.At
    };

    public void Apply(SourceFundsReserved _) => Status = TransactionStatus.Reserved;
    public void Apply(DestinationCredited _) => Status = TransactionStatus.Credited;

    public void Apply(TransactionCompleted @transactionCompleted)
    {
        Status = TransactionStatus.Completed;
        CompletedAt = @transactionCompleted.At;
    }

    public void Apply(TransactionFailed @transactionFailed)
    {
        Status = TransactionStatus.Failed;
        FailureReason = @transactionFailed.Reason;
    }

    public void Apply(TransactionReversed _) => Status = TransactionStatus.Reversed;
    public void Apply(TransactionExpired _) => Status = TransactionStatus.Expired;
}