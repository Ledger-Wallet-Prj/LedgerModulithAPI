using BuildingBlocks.Core.Events.SagaContracts;
using JasperFx.Core;
using Marten;
using Microsoft.Extensions.Logging;
using Transaction.Transaction.Models.Write;
using Wolverine;
using Wolverine.Marten;

namespace Transaction.Transaction.Features;

public sealed record StartTransaction(
    Guid SagaId,
    Guid TransactionId,
    Guid SenderWalletId,
    Guid ReceiverWalletId,
    Guid SenderUserId,
    decimal Amount,
    string Currency,
    string? Note);

// Flags the saga as timed out so in-flight replies can expire and refund safely.
public record TransactionTimeout(Guid Id) : TimeoutMessage(1.Minutes());

public enum TransferStage
{
    AwaitingDebit,
    AwaitingCredit,

    ReconcilingDebit,
    ReconcilingCredit,

    AwaitingRefund
}

/// <summary>
/// Orchestrates a two-step wallet transfer (debit sender first, credit receiver second)
/// and records terminal events on the <c>PaymentTransaction</c> stream.
/// <para><b>Saga flow:</b></para>
/// <list type="bullet">
///   <item><description><c>StartTransaction</c> &#8594; sends <c>DebitSenderWallet</c> and schedules <c>TransactionTimeout</c></description></item>
///   <item><description><c>SenderWalletDebited</c> &#8594; sends <c>CreditReceiverWallet</c> (or <c>TransactionExpired</c> + <c>RefundSenderWallet</c> if <c>TimedOut</c>)</description></item>
///   <item><description><c>ReceiverWalletCredited</c> &#8594; appends <c>TransactionCompleted</c> and completes saga</description></item>
///   <item><description><c>SenderDebitFailed</c> &#8594; appends <c>TransactionFailed</c> or <c>TransactionExpired</c> and completes saga (no refund needed)</description></item>
///   <item><description><c>ReceiverCreditFailed</c> &#8594; appends <c>TransactionFailed</c> or <c>TransactionExpired</c> + sends <c>RefundSenderWallet</c> and completes saga</description></item>
///   <item><description><c>TransactionTimeout</c> &#8594; sets <c>TimedOut</c>; waits for the in-flight reply before completing or refunding</description></item>
/// </list>
/// </summary>
[MartenStore(typeof(ITransactionStore))]
public class TransferMoneySaga : Saga
{
    public Guid Id { get; init; }
    private Guid TransactionId { get; init; }

    private Guid SenderWalletId { get; init; }
    private Guid ReceiverWalletId { get; init; }
    private Guid SenderUserId { get; init; }

    private decimal Amount { get; init; }
    private string Currency { get; init; } = string.Empty;
    private string Note { get; init; } = string.Empty;

    private TransferStage Stage { get; set; }

    private bool TimedOut { get; set; }

    private string FailureCode { get; set; } = string.Empty;
    private string FailureReason { get; set; } = string.Empty;

    private int ReconciliationAttempts { get; set; }
    private int RefundAttempts { get; set; }


    /// <summary>
    /// Start saga, debit sender wallet and schedules the timeout.
    /// </summary>
    public static (TransferMoneySaga, OutgoingMessages) Start(StartTransaction transaction, ILogger<TransferMoneySaga> logger)
    {
        if (transaction.SagaId == Guid.Empty ||
            transaction.TransactionId == Guid.Empty ||
            transaction.SenderWalletId == Guid.Empty ||
            transaction.ReceiverWalletId == Guid.Empty ||
            transaction.SenderUserId == Guid.Empty ||
            transaction.Amount <= 0 ||
            string.IsNullOrWhiteSpace(transaction.Currency))
            throw new ArgumentException("Invalid transaction details.");

        TransferMoneySaga saga = new()
        {
            Id = transaction.SagaId,
            TransactionId = transaction.TransactionId,
            SenderWalletId = transaction.SenderWalletId,
            ReceiverWalletId = transaction.ReceiverWalletId,
            SenderUserId = transaction.SenderUserId,
            Amount = transaction.Amount,
            Currency = transaction.Currency,
            Note = transaction.Note ?? string.Empty,
            Stage = TransferStage.AwaitingDebit
        };

        logger.LogInformation("Starting transfer saga {SagaId}, transaction {TransactionId}", saga.Id, saga.TransactionId);

        // The saga id only travels in headers for sagas that already exist,
        // so it is embedded in the message bodies of everything sent from Start().
        OutgoingMessages outgoing =
        [
            new DebitSenderWallet(
                saga.Id,
                saga.TransactionId,
                saga.SenderWalletId,
                saga.ReceiverWalletId,
                saga.SenderUserId,
                saga.Amount,
                saga.Currency,
                saga.Note,
                DateTimeOffset.UtcNow),

            new TransactionTimeout(saga.Id)
        ];

        return (saga, outgoing);
    }


    // ------------------------------------------------------------
    // DEBIT RESULT
    // ------------------------------------------------------------

    //* Step 1 (success): The Sender has been Debited 
    /// <summary>
    /// Credits the receiver, or expires and refunds if already timed out.
    /// </summary>
    public OutgoingMessages Handle(SenderWalletDebited message, IDocumentSession session, ILogger<TransferMoneySaga> logger)
    {
        if (Stage != TransferStage.AwaitingDebit && Stage != TransferStage.ReconcilingDebit)
            return None();

        logger.LogInformation("Debit confirmed for transaction {TransactionId}", TransactionId);

        if (TimedOut)
        {
            // The timeout fired while the debit was in flight and the debit then landed.
            // Do not continue: give the money back and expire the transaction.
            SetFailure("TRANSACTION_TIMEOUT", "Transaction timed out while waiting for debit.");
            return RequestRefund();
        }

        Stage = TransferStage.AwaitingCredit;

        return
        [
            new CreditReceiverWallet(
                Id,
                TransactionId,
                ReceiverWalletId,
                SenderWalletId,
                Amount,
                Currency,
                Note,
                DateTimeOffset.UtcNow),

            new TransactionTimeout(Id)
        ];
    }

    //* Step 1 (failure)
    /// <summary>
    /// Nothing moved yet, so fail/expire without refunding.
    /// </summary>
    public OutgoingMessages Handle(SenderDebitFailed failure, IDocumentSession session, ILogger<TransferMoneySaga> logger)
    {
        if (Stage != TransferStage.AwaitingDebit && Stage != TransferStage.ReconcilingDebit)
            return None();

        logger.LogWarning("Debit failed for transaction {TransactionId}: {Code} - {Reason}", 
            TransactionId, failure.ReasonCode, failure.Reason);

        // No debit happened, so there is nothing to refund.
        AppendExpiredOrFailed(session, failure.ReasonCode, failure.Reason);

        MarkCompleted();
        return None();
    }

    // ------------------------------------------------------------
    // CREDIT RESULT
    // ------------------------------------------------------------

    //* Step 2 (success): Both sides has been settled
    /// <summary>
    /// The transaction is complete
    /// </summary>
    public OutgoingMessages Handle(ReceiverWalletCredited message, IDocumentSession session, ILogger<TransferMoneySaga> logger)
    {
        if (Stage != TransferStage.AwaitingCredit && Stage != TransferStage.ReconcilingCredit)
            return None();

        // A confirmed receiver credit means the transfer succeeded, even if a timeout message was also received.
        session.Events.Append(TransactionId, new TransactionCompleted(TransactionId, DateTimeOffset.UtcNow));

        logger.LogInformation("Transfer completed: {TransactionId}", TransactionId);

        MarkCompleted();
        return None();
    }

    //* Step 2 (failure): The sender was already debited
    /// <summary>
    /// Fail/Expire and refund the Sender
    /// </summary>
    public OutgoingMessages Handle(ReceiverCreditFailed failure, IDocumentSession session, ILogger<TransferMoneySaga> logger)
    {
        if (Stage != TransferStage.AwaitingCredit && Stage != TransferStage.ReconcilingCredit)
            return None();

        logger.LogWarning("Receiver credit failed for transaction {TransactionId}: {Code} - {Reason}",
            TransactionId, failure.ReasonCode, failure.Reason);

        SetFailure(failure.ReasonCode, failure.Reason);

        // Sender was debited. Do not finish the saga until refund confirmation is received.
        return RequestRefund();
    }

    // ------------------------------------------------------------
    // TIMEOUT AND RECONCILIATION
    // ------------------------------------------------------------

    // Timeout condition.
    // Deleting the saga right away would be unsafe: a wallet command may still be running,
    // if the debit landed after we gave up, the sender would lose money with no credit nothing left to refund them.
    // So we only flag the saga. The reply to the in-flight operation then ends the saga as expired, refunding the sender if needed.
    public OutgoingMessages Handle(TransactionTimeout timeout, ILogger<TransferMoneySaga> logger)
    {
        TimedOut = true;

        logger.LogWarning("Transaction timeout for saga {SagaId}, stage {Stage}", Id, Stage);

        return Reconcile();
    }

    private OutgoingMessages Reconcile()
    {
        ReconciliationAttempts++;

        switch (Stage)
        {
            case TransferStage.AwaitingDebit:
            case TransferStage.ReconcilingDebit:
                Stage = TransferStage.ReconcilingDebit;
                return
                [
                    new GetWalletOperationStatus(Id, TransactionId, SenderWalletId, WalletOperationKind.Debit),
                    new TransactionTimeout(Id)
                ];
            case TransferStage.AwaitingCredit:
            case TransferStage.ReconcilingCredit:
                Stage = TransferStage.ReconcilingCredit;
                return
                [
                    new GetWalletOperationStatus(Id, TransactionId, ReceiverWalletId, WalletOperationKind.Credit),
                    new TransactionTimeout(Id)
                ];
            case TransferStage.AwaitingRefund:
                // Retry the same idempotent refund operation.
                return RequestRefund();
            default:
                return None();
        }
    }

    public OutgoingMessages Handle(WalletOperationStatusResult result, IDocumentSession session, ILogger<TransferMoneySaga> logger)
    {
        if (result.TransactionId != TransactionId || result.SagaId != Id)
            return None();

        if (result.Status == WalletOperationStatus.Unknown)
        {
            logger.LogWarning("Wallet operation outcome still unknown for {TransactionId}", TransactionId);
            return Reconcile();
        }

        if (Stage == TransferStage.ReconcilingDebit && result.Operation == WalletOperationKind.Debit)
        {
            switch (result.Status)
            {
                case WalletOperationStatus.Applied:
                    SetFailure("TRANSACTION_TIMEOUT", "Transaction timed out after sender debit.");
                    return RequestRefund();
                case WalletOperationStatus.NotFound:
                case WalletOperationStatus.Rejected:
                    AppendExpiredOrFailed(session, "TRANSACTION_TIMEOUT", "Transaction expired before sender debit.");
                    MarkCompleted();
                    return None();
            }
        }

        if (Stage == TransferStage.ReconcilingCredit && result.Operation == WalletOperationKind.Credit)
        {
            switch (result.Status)
            {
                case WalletOperationStatus.Applied:
                    session.Events.Append(TransactionId, new TransactionCompleted(TransactionId, DateTimeOffset.UtcNow));
                    MarkCompleted();
                    break;
                case WalletOperationStatus.NotFound:
                case WalletOperationStatus.Rejected:
                    SetFailure("RECEIVER_CREDIT_NOT_COMPLETED", "Receiver credit was not applied.");
                    return RequestRefund();
            }
        }

        return None();
    }

    // ------------------------------------------------------------
    // REFUND / COMPENSATION
    // ------------------------------------------------------------

    private OutgoingMessages RequestRefund()
    {
        Stage = TransferStage.AwaitingRefund;
        RefundAttempts++;

        return
        [
            new RefundSenderWallet(
                Id,
                TransactionId,
                SenderWalletId,
                Amount,
                Currency,
                FailureReason,
                DateTimeOffset.UtcNow),

            new TransactionTimeout(Id)
        ];
    }

    public void Handle(SenderWalletRefunded message, IDocumentSession session, ILogger<TransferMoneySaga> logger)
    {
        if (Stage != TransferStage.AwaitingRefund)
            return;

        logger.LogInformation("Refund confirmed for transaction {TransactionId}", TransactionId);

        // Only record refund completion after the wallet confirms it.
        session.Events.Append(TransactionId, new RefundIssued(TransactionId, message.Amount, DateTimeOffset.UtcNow));

        AppendExpiredOrFailed(session, FailureCode, FailureReason);

        MarkCompleted();
    }

    public OutgoingMessages Handle(SenderWalletRefundFailed failure, ILogger<TransferMoneySaga> logger)
    {
        if (Stage != TransferStage.AwaitingRefund)
            return None();

        logger.LogError("Refund failed for transaction {TransactionId}. Code: {Code}, Reason: {Reason}",
            TransactionId, failure.ReasonCode, failure.Reason);

        // Do not complete the saga. Reconciliation/timeout will retry.
        // return RequestRefund();
        
        // Keep the saga alive. The timeout handler will retry later.
        return [ new TransactionTimeout(Id) ];
    }


    // ------------------------------------------------------------
    // HELPERS
    // ------------------------------------------------------------

    private void SetFailure(string code, string reason)
    {
        FailureCode = code;
        FailureReason = reason;
    }

    private void AppendExpiredOrFailed(IDocumentSession session, string code, string reason)
    {
        object terminalEvent = TimedOut
            ? new TransactionExpired(TransactionId, DateTimeOffset.UtcNow)
            : new TransactionFailed(TransactionId, code, reason, DateTimeOffset.UtcNow);

        session.Events.Append(TransactionId, terminalEvent);
    }

    private static OutgoingMessages None() => new();
}
