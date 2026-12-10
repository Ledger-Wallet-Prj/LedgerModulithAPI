namespace Transaction.Transaction.Models.Write;

public sealed class PaymentTransaction
{
    public Guid Id { get; set; }
    public TransactionType Type { get; set; }
    public TransactionStatus Status { get; set; }
    public Guid SenderWalletId { get; set; }
    public Guid ReceiverWalletId { get; set; }
    public Guid SenderUserId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = null!;
    public string IdempotencyKey { get; set; } = null!;                         // client should generate UUID (v4) itself.
    public string? Note { get; set; }
    public string? FailureReason { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    
    public Guid? RefundTransactionId { get; set; }
    public decimal RefundedAmount { get; set; }
    public DateTimeOffset? RefundedAt { get; set; }

    // Aggregates
    public static PaymentTransaction Create(TransactionInitiated @transactionInitiated) => new()
    {
        Id = @transactionInitiated.TransactionId,
        Type = @transactionInitiated.Type,
        Status = TransactionStatus.Initiated,
        SenderWalletId = @transactionInitiated.SenderWalletId,
        ReceiverWalletId = @transactionInitiated.ReceiverWalletId,
        SenderUserId = @transactionInitiated.SenderUserId,
        Amount = @transactionInitiated.Amount,
        Currency = @transactionInitiated.Currency,
        Note =  @transactionInitiated.Note,
        IdempotencyKey = @transactionInitiated.IdempotencyKey,
        CreatedAt = @transactionInitiated.At
    };

    // public void Apply(SourceFundsReserved _) => Status = TransactionStatus.Reserved;
    // public void Apply(DestinationCredited _) => Status = TransactionStatus.Credited;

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
    
    public void Apply(RefundIssued @refundIssued)
    {
        RefundedAmount = @refundIssued.Amount;
        RefundedAt = @refundIssued.At;
    }

    public void Apply(TransactionRequiresManualReview @review)
    {
        Status = TransactionStatus.ManualReview;
        FailureReason = @review.Reason;
    }
    
    public void Apply(TransactionReversed _) => Status = TransactionStatus.Reversed;
    public void Apply(TransactionExpired _) => Status = TransactionStatus.Expired;
}