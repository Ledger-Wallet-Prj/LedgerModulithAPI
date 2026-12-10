using Transaction.Transaction.Models.Write;

namespace Transaction.Transaction.Models.Read;

public sealed class TransactionReadModel
{
    public Guid Id { get; set; }
    public TransactionType Type { get; set; }
    public TransactionStatus Status { get; set; }
    
    public Guid SenderWalletId { get; set; }
    public Guid ReceiverWalletId { get; set; }
    public Guid SenderUserId { get; set; }
    
    public decimal Amount { get; set; }
    public string Currency { get; set; } = null!;
    
    public string IdempotencyKey { get; set; } = null!;
    
    public string? Note { get; set; }
    public string? FailureReason { get; set; }
    
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    
    public Guid? RefundTransactionId { get; set; }
    public decimal RefundedAmount { get; set; }
    public DateTimeOffset? RefundedAt { get; set; }
}