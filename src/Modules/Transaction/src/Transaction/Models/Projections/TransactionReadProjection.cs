using JasperFx.Events;
using Marten.Events.Aggregation;
using Transaction.Transaction.Models.Read;
using Transaction.Transaction.Models.Write;

namespace Transaction.Transaction.Models.Projections;

public sealed class TransactionReadProjection : SingleStreamProjection<TransactionReadModel, Guid>
{
    public static TransactionReadModel Create(IEvent<TransactionInitiated> @transactionInitiated) => new()
    {
        Id = @transactionInitiated.Data.TransactionId,
        Type = @transactionInitiated.Data.Type,
        Status = TransactionStatus.Initiated,
        SenderWalletId = @transactionInitiated.Data.SenderWalletId,
        ReceiverWalletId = @transactionInitiated.Data.ReceiverWalletId,
        SenderUserId = @transactionInitiated.Data.SenderUserId,
        Amount = @transactionInitiated.Data.Amount,
        Currency = @transactionInitiated.Data.Currency,
        Note = @transactionInitiated.Data.Note,
        IdempotencyKey = @transactionInitiated.Data.IdempotencyKey,
        CreatedAt = @transactionInitiated.Data.At
    };

    // public static void Apply(SourceFundsReserved _, TransactionReadModel model) =>
    //     model.Status = TransactionStatus.Reserved;

    // public static void Apply(DestinationCredited _, TransactionReadModel model) =>
    //     model.Status = TransactionStatus.Credited;

    public static void Apply(TransactionCompleted @transactionCompleted, TransactionReadModel model)
    {
        model.Status = TransactionStatus.Completed;
        model.CompletedAt = @transactionCompleted.At;
    }

    public static void Apply(TransactionFailed @transactionFailed, TransactionReadModel model)
    {
        model.Status = TransactionStatus.Failed;
        model.FailureReason = @transactionFailed.Reason;
    }
    
    public static void Apply(RefundIssued @refundIssued,  TransactionReadModel model)
    {
        model.RefundTransactionId = @refundIssued.TransactionId;
        model.RefundedAmount = @refundIssued.Amount;
        model.RefundedAt = @refundIssued.At;
    }
    
    public static void Apply(TransactionRequiresManualReview @review, TransactionReadModel model)
    {
        model.Status = TransactionStatus.ManualReview;
        model.FailureReason = @review.Reason;
    }

    public static void Apply(TransactionReversed _, TransactionReadModel model) =>
        model.Status = TransactionStatus.Reversed;

    public static void Apply(TransactionExpired _, TransactionReadModel model) =>
        model.Status = TransactionStatus.Expired;
}