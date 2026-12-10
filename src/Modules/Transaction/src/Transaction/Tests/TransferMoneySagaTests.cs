// using System.Text.Json;
// using BuildingBlocks.Core.Events.SagaContracts;
// using Marten;
// using Microsoft.Extensions.Logging;
// using Transaction.Transaction.Features;
// using Transaction.Transaction.Models.Write;
// using Wolverine;
// using Xunit;
//
// namespace Transaction.Transaction.Tests;
//
// public class TransferMoneySagaTests
// {
//     private sealed class Fixture
//     {
//         public readonly Guid SagaId = Guid.NewGuid();
//         public readonly Guid TransactionId = Guid.NewGuid();
//         public readonly Guid Sender = Guid.NewGuid();
//         public readonly Guid Receiver = Guid.NewGuid();
//         public readonly Guid User = Guid.NewGuid();
//         public const decimal Amount = 25m;
//         public const string Currency = "USD";
//
//         public readonly IDocumentSession Session = TestHelpers.NewSession();
//         public TransferMoneySaga Saga;
//         public readonly OutgoingMessages StartMessages;
//
//         public Fixture()
//         {
//             (Saga, StartMessages) = TransferMoneySaga.Start(
//                 new StartTransaction(SagaId, TransactionId, Sender, Receiver, User, Amount, Currency, "rent"),
//                 L);
//         }
//
//         private static ILogger<TransferMoneySaga> L => TestHelpers.SagaLog;
//
//         public OutgoingMessages Debited() => Saga.Handle(new SenderWalletDebited(SagaId), Session, L);
//         public OutgoingMessages DebitFailed(string code = "INSUFFICIENT_FUNDS") =>
//             Saga.Handle(new SenderDebitFailed(SagaId, code, "debit failed"), Session, L);
//         public OutgoingMessages Credited() => Saga.Handle(new ReceiverWalletCredited(SagaId), Session, L);
//         public OutgoingMessages CreditFailed(string code = "RECEIVER_WALLET_NOT_FOUND") =>
//             Saga.Handle(new ReceiverCreditFailed(SagaId, code, "credit failed"), Session, L);
//         public OutgoingMessages Timeout() => Saga.Handle(new TransactionTimeout(SagaId), Session, L);
//         public void Refunded() =>
//             Saga.Handle(new SenderWalletRefunded(SagaId, TransactionId, Sender, Amount, Currency), Session, L);
//         public OutgoingMessages RefundFailed() =>
//             Saga.Handle(new SenderWalletRefundFailed(SagaId, TransactionId, Sender, "WALLET_ERROR", "boom"), L);
//
//         public OutgoingMessages Status(WalletOperationKind kind, WalletOperationStatus status, Guid? walletId = null) =>
//             Saga.Handle(new WalletOperationStatusResult(
//                 SagaId, TransactionId, walletId ?? (kind == WalletOperationKind.Credit ? Receiver : Sender),
//                 kind, status), Session, L);
//     }
//
//     // ------------------------------------------------------------------
//     // Start
//     // ------------------------------------------------------------------
//
//     [Fact]
//     public void Start_sends_debit_with_saga_id_in_body_and_schedules_one_timeout()
//     {
//         Fixture f = new();
//
//         DebitSenderWallet debit = Assert.Single(f.StartMessages.OfType<DebitSenderWallet>());
//         Assert.Equal(f.SagaId, debit.SagaId);
//         Assert.Equal(f.TransactionId, debit.TransactionId);
//         Assert.Equal(f.Sender, debit.SenderWalletId);
//         Assert.Equal(f.Receiver, debit.ReceiverWalletId);
//         Assert.Equal(f.User, debit.SenderUserId);
//         Assert.Equal(Fixture.Amount, debit.Amount);
//
//         TransactionTimeout timeout = Assert.Single(f.StartMessages.OfType<TransactionTimeout>());
//         Assert.Equal(f.SagaId, timeout.Id);
//         Assert.Equal(TimeSpan.FromMinutes(1), timeout.DelayTime);
//         Assert.False(f.Saga.IsCompleted());
//     }
//
//     [Theory]
//     [InlineData("sagaId")]
//     [InlineData("transactionId")]
//     [InlineData("sender")]
//     [InlineData("receiver")]
//     [InlineData("user")]
//     [InlineData("amount")]
//     [InlineData("currency")]
//     public void Start_rejects_invalid_details(string invalid)
//     {
//         Guid Id(string name) => invalid == name ? Guid.Empty : Guid.NewGuid();
//
//         StartTransaction cmd = new(
//             Id("sagaId"), Id("transactionId"), Id("sender"), Id("receiver"), Id("user"),
//             invalid == "amount" ? 0m : 10m,
//             invalid == "currency" ? " " : "USD",
//             null);
//
//         Assert.Throws<ArgumentException>(() => TransferMoneySaga.Start(cmd, TestHelpers.SagaLog));
//     }
//
//     // ------------------------------------------------------------------
//     // Happy path
//     // ------------------------------------------------------------------
//
//     [Fact]
//     public void Debit_confirmed_sends_credit_and_no_extra_timer()
//     {
//         Fixture f = new();
//
//         OutgoingMessages result = f.Debited();
//
//         CreditReceiverWallet credit = Assert.Single(result.OfType<CreditReceiverWallet>());
//         Assert.Equal(f.SagaId, credit.SagaId);
//         Assert.Equal(f.Receiver, credit.ReceiverWalletId);
//         Assert.Equal(f.Sender, credit.SenderWalletId);
//         Assert.Equal(Fixture.Amount, credit.Amount);
//         Assert.Empty(result.OfType<RefundSenderWallet>());
//         Assert.Empty(result.OfType<TransactionTimeout>());
//         Assert.Empty(f.Session.AppendedEvents<TransactionCompleted>());
//         Assert.False(f.Saga.IsCompleted());
//     }
//
//     [Fact]
//     public void Credit_confirmed_completes_transaction_and_saga()
//     {
//         Fixture f = new();
//         f.Debited();
//
//         OutgoingMessages result = f.Credited();
//
//         Assert.Empty(result);
//         TransactionCompleted done = Assert.Single(f.Session.AppendedEvents<TransactionCompleted>());
//         Assert.Equal(f.TransactionId, done.TransactionId);
//         Assert.True(f.Saga.IsCompleted());
//     }
//
//     // ------------------------------------------------------------------
//     // Debit failure
//     // ------------------------------------------------------------------
//
//     [Fact]
//     public void Debit_failure_fails_transaction_without_refund()
//     {
//         Fixture f = new();
//
//         OutgoingMessages result = f.DebitFailed("INSUFFICIENT_FUNDS");
//
//         Assert.Empty(result);
//         TransactionFailed failed = Assert.Single(f.Session.AppendedEvents<TransactionFailed>());
//         Assert.Equal("INSUFFICIENT_FUNDS", failed.ReasonCode);
//         Assert.Empty(f.Session.AppendedEvents<TransactionExpired>());
//         Assert.Empty(f.Session.AppendedEvents<RefundIssued>());
//         Assert.True(f.Saga.IsCompleted());
//     }
//
//     [Fact]
//     public void Debit_failure_after_timeout_expires_instead_of_failing()
//     {
//         Fixture f = new();
//         f.Timeout();
//
//         f.DebitFailed();
//
//         Assert.Single(f.Session.AppendedEvents<TransactionExpired>());
//         Assert.Empty(f.Session.AppendedEvents<TransactionFailed>());
//         Assert.True(f.Saga.IsCompleted());
//     }
//
//     // ------------------------------------------------------------------
//     // Credit failure -> refund
//     // ------------------------------------------------------------------
//
//     [Fact]
//     public void Credit_failure_requests_refund_and_keeps_saga_alive()
//     {
//         Fixture f = new();
//         f.Debited();
//
//         OutgoingMessages result = f.CreditFailed("RECEIVER_WALLET_NOT_ACTIVE");
//
//         RefundSenderWallet refund = Assert.Single(result.OfType<RefundSenderWallet>());
//         Assert.Equal(f.Sender, refund.SenderWalletId);
//         Assert.Equal(Fixture.Amount, refund.Amount);
//         Assert.Equal("credit failed", refund.Reason);
//         Assert.Empty(result.OfType<TransactionTimeout>());
//
//         // Nothing terminal until the wallet confirms the refund.
//         Assert.Empty(f.Session.AppendedEvents<TransactionFailed>());
//         Assert.Empty(f.Session.AppendedEvents<RefundIssued>());
//         Assert.False(f.Saga.IsCompleted());
//     }
//
//     [Fact]
//     public void Refund_confirmation_records_refund_then_failed_and_completes()
//     {
//         Fixture f = new();
//         f.Debited();
//         f.CreditFailed("RECEIVER_WALLET_NOT_ACTIVE");
//
//         f.Refunded();
//
//         RefundIssued refund = Assert.Single(f.Session.AppendedEvents<RefundIssued>());
//         Assert.Equal(Fixture.Amount, refund.Amount);
//         TransactionFailed failed = Assert.Single(f.Session.AppendedEvents<TransactionFailed>());
//         Assert.Equal("RECEIVER_WALLET_NOT_ACTIVE", failed.ReasonCode);
//         Assert.True(f.Saga.IsCompleted());
//     }
//
//     [Fact]
//     public void Credit_failure_after_timeout_ends_as_expired_after_refund()
//     {
//         Fixture f = new();
//         f.Debited();
//         f.Timeout();
//         f.CreditFailed();
//
//         f.Refunded();
//
//         Assert.Single(f.Session.AppendedEvents<TransactionExpired>());
//         Assert.Empty(f.Session.AppendedEvents<TransactionFailed>());
//         Assert.True(f.Saga.IsCompleted());
//     }
//
//     [Fact]
//     public void Refund_failure_keeps_saga_alive_and_next_tick_retries_refund_and_rearms_timer()
//     {
//         Fixture f = new();
//         f.Debited();
//         f.CreditFailed();
//
//         OutgoingMessages afterFailure = f.RefundFailed();
//
//         Assert.Empty(afterFailure);
//         Assert.False(f.Saga.IsCompleted());
//
//         OutgoingMessages retry = f.Timeout();
//
//         Assert.Single(retry.OfType<RefundSenderWallet>());
//         Assert.Single(retry.OfType<TransactionTimeout>());
//         Assert.False(f.Saga.IsCompleted());
//     }
//
//     [Fact]
//     public void Refund_confirmation_is_ignored_when_no_refund_was_requested()
//     {
//         Fixture f = new();
//         f.Debited();
//
//         f.Refunded();
//
//         Assert.Empty(f.Session.AppendedEvents<RefundIssued>());
//         Assert.False(f.Saga.IsCompleted());
//     }
//
//     // ------------------------------------------------------------------
//     // Timeout + reply race
//     // ------------------------------------------------------------------
//
//     [Fact]
//     public void Timeout_while_awaiting_debit_queries_sender_debit_status_and_rearms_one_timer()
//     {
//         Fixture f = new();
//
//         OutgoingMessages result = f.Timeout();
//
//         GetWalletOperationStatus query = Assert.Single(result.OfType<GetWalletOperationStatus>());
//         Assert.Equal(f.Sender, query.WalletId);
//         Assert.Equal(WalletOperationKind.Debit, query.Operation);
//         Assert.Equal(f.TransactionId, query.TransactionId);
//         Assert.Single(result.OfType<TransactionTimeout>());
//         Assert.False(f.Saga.IsCompleted());
//     }
//
//     [Fact]
//     public void Timeout_while_awaiting_credit_queries_receiver_credit_status()
//     {
//         Fixture f = new();
//         f.Debited();
//
//         OutgoingMessages result = f.Timeout();
//
//         GetWalletOperationStatus query = Assert.Single(result.OfType<GetWalletOperationStatus>());
//         Assert.Equal(f.Receiver, query.WalletId);
//         Assert.Equal(WalletOperationKind.Credit, query.Operation);
//     }
//
//     [Fact]
//     public void Debit_landing_after_timeout_refunds_instead_of_crediting()
//     {
//         Fixture f = new();
//         f.Timeout();
//
//         OutgoingMessages result = f.Debited();
//
//         Assert.Single(result.OfType<RefundSenderWallet>());
//         Assert.Empty(result.OfType<CreditReceiverWallet>());
//
//         f.Refunded();
//
//         Assert.Single(f.Session.AppendedEvents<RefundIssued>());
//         Assert.Single(f.Session.AppendedEvents<TransactionExpired>());
//         Assert.True(f.Saga.IsCompleted());
//     }
//
//     [Fact]
//     public void Credit_landing_after_timeout_still_completes_the_transfer()
//     {
//         Fixture f = new();
//         f.Debited();
//         f.Timeout();
//
//         f.Credited();
//
//         Assert.Single(f.Session.AppendedEvents<TransactionCompleted>());
//         Assert.Empty(f.Session.AppendedEvents<TransactionExpired>());
//         Assert.True(f.Saga.IsCompleted());
//     }
//
//     // ------------------------------------------------------------------
//     // Reconciliation results
//     // ------------------------------------------------------------------
//
//     [Fact]
//     public void Debit_reconciled_as_applied_triggers_refund()
//     {
//         Fixture f = new();
//         f.Timeout();
//
//         OutgoingMessages result = f.Status(WalletOperationKind.Debit, WalletOperationStatus.Applied);
//
//         Assert.Single(result.OfType<RefundSenderWallet>());
//         Assert.False(f.Saga.IsCompleted());
//
//         f.Refunded();
//         Assert.Single(f.Session.AppendedEvents<TransactionExpired>());
//         Assert.True(f.Saga.IsCompleted());
//     }
//
//     [Theory]
//     [InlineData(WalletOperationStatus.NotFound)]
//     [InlineData(WalletOperationStatus.Rejected)]
//     public void Debit_reconciled_as_absent_expires_without_refund(WalletOperationStatus status)
//     {
//         Fixture f = new();
//         f.Timeout();
//
//         OutgoingMessages result = f.Status(WalletOperationKind.Debit, status);
//
//         Assert.Empty(result);
//         Assert.Single(f.Session.AppendedEvents<TransactionExpired>());
//         Assert.Empty(f.Session.AppendedEvents<RefundIssued>());
//         Assert.True(f.Saga.IsCompleted());
//     }
//
//     [Fact]
//     public void Credit_reconciled_as_applied_completes_transaction()
//     {
//         Fixture f = new();
//         f.Debited();
//         f.Timeout();
//
//         f.Status(WalletOperationKind.Credit, WalletOperationStatus.Applied);
//
//         Assert.Single(f.Session.AppendedEvents<TransactionCompleted>());
//         Assert.True(f.Saga.IsCompleted());
//     }
//
//     [Theory]
//     [InlineData(WalletOperationStatus.NotFound)]
//     [InlineData(WalletOperationStatus.Rejected)]
//     public void Credit_reconciled_as_absent_refunds_sender(WalletOperationStatus status)
//     {
//         Fixture f = new();
//         f.Debited();
//         f.Timeout();
//
//         OutgoingMessages result = f.Status(WalletOperationKind.Credit, status);
//
//         Assert.Single(result.OfType<RefundSenderWallet>());
//         Assert.False(f.Saga.IsCompleted());
//
//         f.Refunded();
//
//         Assert.Single(f.Session.AppendedEvents<TransactionExpired>());
//         Assert.True(f.Saga.IsCompleted());
//     }
//
//     [Fact]
//     public void Unknown_status_does_not_requery_immediately_or_end_the_saga()
//     {
//         Fixture f = new();
//         f.Timeout();
//
//         OutgoingMessages result = f.Status(WalletOperationKind.Debit, WalletOperationStatus.Unknown);
//
//         Assert.Empty(result); // no hot loop; the next timer tick asks again
//         Assert.False(f.Saga.IsCompleted());
//         Assert.Empty(f.Session.Appended().OfType<object>().Where(e =>
//             e is TransactionExpired or TransactionFailed or TransactionCompleted));
//     }
//
//     [Fact]
//     public void Status_result_for_another_saga_or_transaction_is_ignored()
//     {
//         Fixture f = new();
//         f.Timeout();
//
//         OutgoingMessages wrongSaga = f.Saga.Handle(
//             new WalletOperationStatusResult(Guid.NewGuid(), f.TransactionId, f.Sender,
//                 WalletOperationKind.Debit, WalletOperationStatus.NotFound), f.Session, TestHelpers.SagaLog);
//         OutgoingMessages wrongTx = f.Saga.Handle(
//             new WalletOperationStatusResult(f.SagaId, Guid.NewGuid(), f.Sender,
//                 WalletOperationKind.Debit, WalletOperationStatus.NotFound), f.Session, TestHelpers.SagaLog);
//
//         Assert.Empty(wrongSaga);
//         Assert.Empty(wrongTx);
//         Assert.False(f.Saga.IsCompleted());
//     }
//
//     [Fact]
//     public void Status_result_for_the_wrong_stage_is_ignored()
//     {
//         Fixture f = new();
//         f.Debited();
//         f.Timeout(); // now ReconcilingCredit
//
//         OutgoingMessages result = f.Status(WalletOperationKind.Debit, WalletOperationStatus.NotFound, f.Sender);
//
//         Assert.Empty(result);
//         Assert.False(f.Saga.IsCompleted());
//         Assert.Empty(f.Session.AppendedEvents<TransactionExpired>());
//     }
//
//     // ------------------------------------------------------------------
//     // Bounded retries -> manual review
//     // ------------------------------------------------------------------
//
//     [Fact]
//     public void Unresolvable_reconciliation_escalates_to_manual_review_and_stops_the_timer()
//     {
//         Fixture f = new();
//
//         for (int i = 0; i < TransferMoneySaga.MaxReconciliationAttempts; i++)
//         {
//             OutgoingMessages tick = f.Timeout();
//             Assert.Single(tick.OfType<GetWalletOperationStatus>());
//             Assert.Single(tick.OfType<TransactionTimeout>());
//         }
//
//         OutgoingMessages last = f.Timeout();
//
//         Assert.Empty(last.OfType<TransactionTimeout>());
//         Assert.Empty(last.OfType<GetWalletOperationStatus>());
//         Assert.Single(f.Session.AppendedEvents<TransactionRequiresManualReview>());
//         Assert.True(f.Saga.IsCompleted());
//     }
//
//     [Fact]
//     public void Unresolvable_refund_escalates_to_manual_review_after_max_attempts()
//     {
//         Fixture f = new();
//         f.Debited();
//         f.CreditFailed(); // refund attempt 1
//
//         for (int attempt = 2; attempt <= TransferMoneySaga.MaxRefundAttempts; attempt++)
//         {
//             f.RefundFailed();
//             OutgoingMessages tick = f.Timeout();
//             Assert.Single(tick.OfType<RefundSenderWallet>());
//         }
//
//         f.RefundFailed();
//         OutgoingMessages last = f.Timeout();
//
//         Assert.Empty(last.OfType<RefundSenderWallet>());
//         Assert.Empty(last.OfType<TransactionTimeout>());
//         TransactionRequiresManualReview review = Assert.Single(f.Session.AppendedEvents<TransactionRequiresManualReview>());
//         Assert.Equal(f.TransactionId, review.TransactionId);
//         Assert.Empty(f.Session.AppendedEvents<RefundIssued>());
//         Assert.True(f.Saga.IsCompleted());
//     }
//
//     // ------------------------------------------------------------------
//     // Duplicates / out-of-order replies
//     // ------------------------------------------------------------------
//
//     [Fact]
//     public void Duplicate_debit_reply_does_not_send_a_second_credit()
//     {
//         Fixture f = new();
//         f.Debited();
//
//         Assert.Empty(f.Debited());
//     }
//
//     [Fact]
//     public void Late_debit_reply_during_refund_is_ignored()
//     {
//         Fixture f = new();
//         f.Debited();
//         f.CreditFailed();
//
//         Assert.Empty(f.Debited());
//         Assert.False(f.Saga.IsCompleted());
//     }
//
//     [Fact]
//     public void Credit_reply_before_debit_is_ignored()
//     {
//         Fixture f = new();
//
//         Assert.Empty(f.Credited());
//         Assert.Empty(f.Session.AppendedEvents<TransactionCompleted>());
//         Assert.False(f.Saga.IsCompleted());
//     }
//
//     // ------------------------------------------------------------------
//     // Persistence
//     // ------------------------------------------------------------------
//
//     [Fact]
//     public void Saga_state_survives_serialization_round_trip()
//     {
//         Fixture f = new();
//         f.Debited(); // AwaitingCredit
//
//         string json = JsonSerializer.Serialize(f.Saga);
//         TransferMoneySaga restored = JsonSerializer.Deserialize<TransferMoneySaga>(json)!;
//
//         Assert.Equal(f.SagaId, restored.Id);
//         Assert.Equal(f.TransactionId, restored.TransactionId);
//         Assert.Equal(TransferStage.AwaitingCredit, restored.Stage);
//
//         // The restored saga continues the flow, which proves private-looking state was not lost.
//         restored.Handle(new ReceiverWalletCredited(f.SagaId), f.Session, TestHelpers.SagaLog);
//         Assert.Single(f.Session.AppendedEvents<TransactionCompleted>());
//         Assert.True(restored.IsCompleted());
//     }
// }