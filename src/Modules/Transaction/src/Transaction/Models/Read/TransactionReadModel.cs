using Transaction.Transaction.Models.Write;

namespace Transaction.Transaction.Models.Read;

public sealed class TransactionReadModel
{
    public Guid Id { get; set; }
    public TransactionType Type { get; set; }
    public TransactionStatus Status { get; set; }
    
    public Guid SourceWalletId { get; set; }
    public Guid DestinationWalletId { get; set; }
    public Guid InitiatorUserId { get; set; }
    
    public decimal Amount { get; set; }
    public decimal ServiceFee { get; set; }
    public string Currency { get; set; } = null!;

    public Guid? OutletId { get; set; }

    public string IdempotencyKey { get; set; } = null!;
    
    public string? Note { get; set; }
    public string? FailureReason { get; set; }
    
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
}