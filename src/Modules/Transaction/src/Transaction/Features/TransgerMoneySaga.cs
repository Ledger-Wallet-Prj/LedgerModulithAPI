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

    AwaitingRefund,
    
    ManualReview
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
    public const int MaxReconciliationAttempts = 10;
    public const int MaxRefundAttempts = 5;
    
    public Guid Id { get; set; }
    public Guid TransactionId { get; set; }

    public Guid SenderWalletId { get; set; }
    public Guid ReceiverWalletId { get; set; }
    public Guid SenderUserId { get; set; }

    public decimal Amount { get; set; }
    public string Currency { get; set; } = string.Empty;
    public string Note { get; set; } = string.Empty;

    public TransferStage Stage { get; set; }

    public bool TimedOut { get; set; }

    public string FailureCode { get; set; } = string.Empty;
    public string FailureReason { get; set; } = string.Empty;

    public int ReconciliationAttempts { get; set; }
    public int RefundAttempts { get; set; }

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
            return RequestRefund(session, logger);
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

            // new TransactionTimeout(Id)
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
        return RequestRefund(session, logger);
    }

    // ------------------------------------------------------------
    // TIMEOUT AND RECONCILIATION
    // ------------------------------------------------------------

    // Deleting the saga on timeout would be unsafe: a wallet command may still be running. So we only flag the saga
    // and ask the wallet what happened. For debit/credit the wallet fences the transaction when it answers NotFound,
    // so a command still in flight can never be applied after the saga has given up on it.
    // This handler is the only place the timer is re-armed (one chain per saga).p
    public OutgoingMessages Handle(TransactionTimeout timeout, IDocumentSession session, ILogger<TransferMoneySaga> logger)
    {
        TimedOut = true;

        logger.LogWarning("Transaction timeout for saga {SagaId}, stage {Stage}", Id, Stage);
        
        OutgoingMessages result = Reconcile(session, logger);

        if (!IsCompleted())
            result.Add(new TransactionTimeout(Id));

        return result;
    }

    private OutgoingMessages Reconcile(IDocumentSession session, ILogger<TransferMoneySaga> logger)
    {
        switch (Stage)
        {
            case TransferStage.AwaitingDebit:
            case TransferStage.ReconcilingDebit:
                if (++ReconciliationAttempts > MaxReconciliationAttempts)
                    return EscalateToManualReview(session, logger, "Sender debit outcome could not be established.");

                Stage = TransferStage.ReconcilingDebit;
                return [new GetWalletOperationStatus(Id, TransactionId, SenderWalletId, WalletOperationKind.Debit)];

            case TransferStage.AwaitingCredit:
            case TransferStage.ReconcilingCredit:
                if (++ReconciliationAttempts > MaxReconciliationAttempts)
                    return EscalateToManualReview(session, logger, "Receiver credit outcome could not be established.");

                Stage = TransferStage.ReconcilingCredit;
                return [new GetWalletOperationStatus(Id, TransactionId, ReceiverWalletId, WalletOperationKind.Credit)];

            case TransferStage.AwaitingRefund:
                // Retry the same idempotent refund operation.
                return RequestRefund(session, logger);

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
            // Do not re-query here (that would hot-loop); the next timer tick asks again.
            logger.LogWarning("Wallet operation outcome still unknown for {TransactionId}", TransactionId);
            return None();
        }

        if (Stage == TransferStage.ReconcilingDebit && result.Operation == WalletOperationKind.Debit)
        {
            switch (result.Status)
            {
                case WalletOperationStatus.Applied:
                    SetFailure("TRANSACTION_TIMEOUT", "Transaction timed out after sender debit.");
                    return RequestRefund(session, logger);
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
                    return RequestRefund(session, logger);
            }
        }

        return None();
    }

    // ------------------------------------------------------------
    // REFUND / COMPENSATION
    // ------------------------------------------------------------

    private OutgoingMessages RequestRefund(IDocumentSession session, ILogger<TransferMoneySaga> logger)
    {
        if (RefundAttempts >= MaxRefundAttempts)
            return EscalateToManualReview(session, logger, "Sender refund could not be completed.");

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
                DateTimeOffset.UtcNow)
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
        
        // Keep the saga alive; the next timer tick retries (bounded by MaxRefundAttempts).
        return None();
    }

    
    // ------------------------------------------------------------
    // LATE MESSAGES (saga already completed and deleted)
    // ------------------------------------------------------------

    public static void NotFound(TransactionTimeout message) { }

    public static void NotFound(SenderWalletDebited message, ILogger<TransferMoneySaga> logger) => Late(logger, message);
    public static void NotFound(SenderDebitFailed message, ILogger<TransferMoneySaga> logger) => Late(logger, message);
    public static void NotFound(ReceiverWalletCredited message, ILogger<TransferMoneySaga> logger) => Late(logger, message);
    public static void NotFound(ReceiverCreditFailed message, ILogger<TransferMoneySaga> logger) => Late(logger, message);
    public static void NotFound(WalletOperationStatusResult message, ILogger<TransferMoneySaga> logger) => Late(logger, message);
    public static void NotFound(SenderWalletRefunded message, ILogger<TransferMoneySaga> logger) => Late(logger, message);
    public static void NotFound(SenderWalletRefundFailed message, ILogger<TransferMoneySaga> logger) => Late(logger, message);

    private static void Late(ILogger<TransferMoneySaga> logger, object message) =>
        logger.LogWarning("Ignoring late {MessageType}: transfer saga already completed", message.GetType().Name);


    // ------------------------------------------------------------
    // HELPERS
    // ------------------------------------------------------------

    private OutgoingMessages EscalateToManualReview(IDocumentSession session, ILogger<TransferMoneySaga> logger, string reason)
    {
        logger.LogError("Transaction {TransactionId} needs manual review: {Reason}", TransactionId, reason);

        Stage = TransferStage.ManualReview;
        session.Events.Append(TransactionId,
            new TransactionRequiresManualReview(TransactionId, reason, DateTimeOffset.UtcNow));

        MarkCompleted();
        return None();
    }
    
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
