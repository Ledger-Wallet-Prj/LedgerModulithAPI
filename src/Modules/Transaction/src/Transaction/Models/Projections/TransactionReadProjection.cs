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
        SourceWalletId = @transactionInitiated.Data.SourceWalletId,
        DestinationWalletId = @transactionInitiated.Data.DestinationWalletId,
        InitiatorUserId = @transactionInitiated.Data.InitiatorUserId,
        Amount = @transactionInitiated.Data.Amount,
        ServiceFee = @transactionInitiated.Data.ServiceFee,
        Currency = @transactionInitiated.Data.Currency,
        IdempotencyKey = @transactionInitiated.Data.IdempotencyKey,
        CreatedAt = @transactionInitiated.Data.At
    };

    public static void Apply(SourceFundsReserved _, TransactionReadModel model) =>
        model.Status = TransactionStatus.Reserved;

    public static void Apply(DestinationCredited _, TransactionReadModel model) =>
        model.Status = TransactionStatus.Credited;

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

    public static void Apply(TransactionReversed _, TransactionReadModel model) =>
        model.Status = TransactionStatus.Reversed;

    public void Apply(TransactionExpired _, TransactionReadModel model) => model.Status = TransactionStatus.Expired;
}