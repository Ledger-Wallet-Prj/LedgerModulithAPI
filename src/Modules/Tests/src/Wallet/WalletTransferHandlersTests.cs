using BuildingBlocks.Core.Events.SagaContracts;
using LedgerWallet.LedgerWallet.Features;
using LedgerWallet.LedgerWallet.Models.Write;
using Wolverine;
using Wolverine.Marten;
using Xunit;

namespace Tests.Wallet;

public class WalletTransferHandlersTests
{
    private static readonly Guid Saga = Guid.NewGuid();

    private static DebitSenderWallet Debit(LedgerWallet.LedgerWallet.Models.Write.Wallet sender, Guid user, Guid tx, decimal amount = 25m, Guid? receiver = null) =>
        new(Saga, tx, sender.Id, receiver ?? Guid.NewGuid(), user, amount, "USD", "", DateTimeOffset.UtcNow);

    private static CreditReceiverWallet Credit(LedgerWallet.LedgerWallet.Models.Write.Wallet receiver, Guid tx, decimal amount = 25m) =>
        new(Saga, tx, receiver.Id, Guid.NewGuid(), amount, "USD", "", DateTimeOffset.UtcNow);

    private static RefundSenderWallet Refund(LedgerWallet.LedgerWallet.Models.Write.Wallet sender, Guid tx, decimal amount = 25m, string currency = "USD") =>
        new(Saga, tx, sender.Id, amount, currency, "credit failed", DateTimeOffset.UtcNow);

    private static GetWalletOperationStatus Query(LedgerWallet.LedgerWallet.Models.Write.Wallet wallet, Guid tx, WalletOperationKind kind) =>
        new(Saga, tx, wallet.Id, kind);

    private static T Reply<T>(OutgoingMessages replies) => Assert.IsType<T>(Assert.Single(replies));

    // ---------------- debit ----------------

    [Fact]
    public void Debit_applies_event_and_replies_debited()
    {
        Guid user = Guid.NewGuid();
        LedgerWallet.LedgerWallet.Models.Write.Wallet sender = TestHelpers.OpenWallet(user, 100m);

        (Events events, OutgoingMessages replies) = WalletTransferHandlers.Handle(Debit(sender, user, Guid.NewGuid()), sender);

        Assert.IsType<WalletDebited>(Assert.Single(events));
        Reply<SenderWalletDebited>(replies);
    }

    [Fact]
    public void Debit_is_idempotent_for_the_same_transaction()
    {
        Guid user = Guid.NewGuid();
        Guid tx = Guid.NewGuid();
        LedgerWallet.LedgerWallet.Models.Write.Wallet sender = TestHelpers.OpenWallet(user, 100m);
        DebitSenderWallet cmd = Debit(sender, user, tx);

        (Events first, _) = WalletTransferHandlers.Handle(cmd, sender);
        sender.ApplyAll(first);
        (Events second, OutgoingMessages replies) = WalletTransferHandlers.Handle(cmd, sender);

        Assert.Empty(second);
        Reply<SenderWalletDebited>(replies);
        Assert.Equal(75m, sender.Balance);
    }

    [Fact]
    public void Debit_with_different_amount_for_same_transaction_conflicts()
    {
        Guid user = Guid.NewGuid();
        Guid tx = Guid.NewGuid();
        LedgerWallet.LedgerWallet.Models.Write.Wallet sender = TestHelpers.OpenWallet(user, 100m);
        sender.ApplyAll(WalletTransferHandlers.Handle(Debit(sender, user, tx), sender).Item1);

        (Events events, OutgoingMessages replies) = WalletTransferHandlers.Handle(Debit(sender, user, tx, 30m), sender);

        Assert.Empty(events);
        Assert.Equal("IDEMPOTENCY_CONFLICT", Reply<SenderDebitFailed>(replies).ReasonCode);
    }

    [Theory]
    [InlineData("missing", "SENDER_WALLET_NOT_FOUND")]
    [InlineData("owner", "NOT_WALLET_OWNER")]
    [InlineData("funds", "INSUFFICIENT_FUNDS")]
    public void Debit_failures_reply_with_reason_and_write_nothing(string scenario, string expectedCode)
    {
        Guid user = Guid.NewGuid();
        LedgerWallet.LedgerWallet.Models.Write.Wallet sender = TestHelpers.OpenWallet(user, scenario == "funds" ? 5m : 100m);
        Guid caller = scenario == "owner" ? Guid.NewGuid() : user;
        LedgerWallet.LedgerWallet.Models.Write.Wallet? target = scenario == "missing" ? null : sender;

        (Events events, OutgoingMessages replies) =
            WalletTransferHandlers.Handle(Debit(sender, caller, Guid.NewGuid()), target);

        Assert.Empty(events);
        Assert.Equal(expectedCode, Reply<SenderDebitFailed>(replies).ReasonCode);
    }

    // ---------------- credit ----------------

    [Fact]
    public void Credit_applies_event_and_replies_credited_and_is_idempotent()
    {
        LedgerWallet.LedgerWallet.Models.Write.Wallet receiver = TestHelpers.OpenWallet(Guid.NewGuid(), 0m);
        CreditReceiverWallet cmd = Credit(receiver, Guid.NewGuid());

        (Events first, OutgoingMessages r1) = WalletTransferHandlers.Handle(cmd, receiver);
        receiver.ApplyAll(first);
        (Events second, OutgoingMessages r2) = WalletTransferHandlers.Handle(cmd, receiver);

        Assert.IsType<WalletCredited>(Assert.Single(first));
        Reply<ReceiverWalletCredited>(r1);
        Assert.Empty(second);
        Reply<ReceiverWalletCredited>(r2);
        Assert.Equal(25m, receiver.Balance);
    }

    [Fact]
    public void Credit_to_missing_wallet_fails()
    {
        (Events events, OutgoingMessages replies) =
            WalletTransferHandlers.Handle(Credit(TestHelpers.OpenWallet(Guid.NewGuid(), 0m), Guid.NewGuid()), null);

        Assert.Empty(events);
        Assert.Equal("RECEIVER_WALLET_NOT_FOUND", Reply<ReceiverCreditFailed>(replies).ReasonCode);
    }

    // ---------------- refund (must always reply) ----------------

    [Fact]
    public void Refund_applies_event_and_replies_refunded()
    {
        Guid user = Guid.NewGuid();
        Guid tx = Guid.NewGuid();
        LedgerWallet.LedgerWallet.Models.Write.Wallet sender = TestHelpers.OpenWallet(user, 100m);
        sender.ApplyAll(WalletTransferHandlers.Handle(Debit(sender, user, tx), sender).Item1);

        (Events events, OutgoingMessages replies) = WalletTransferHandlers.Handle(Refund(sender, tx), sender);
        sender.ApplyAll(events);

        Assert.IsType<WalletDebitRefunded>(Assert.Single(events));
        SenderWalletRefunded reply = Reply<SenderWalletRefunded>(replies);
        Assert.Equal(Saga, reply.SagaId);
        Assert.Equal(tx, reply.TransactionId);
        Assert.Equal(100m, sender.Balance);
    }

    [Fact]
    public void Repeated_refund_replies_refunded_without_refunding_twice()
    {
        Guid user = Guid.NewGuid();
        Guid tx = Guid.NewGuid();
        LedgerWallet.LedgerWallet.Models.Write.Wallet sender = TestHelpers.OpenWallet(user, 100m);
        sender.ApplyAll(WalletTransferHandlers.Handle(Debit(sender, user, tx), sender).Item1);
        sender.ApplyAll(WalletTransferHandlers.Handle(Refund(sender, tx), sender).Item1);

        (Events events, OutgoingMessages replies) = WalletTransferHandlers.Handle(Refund(sender, tx), sender);

        Assert.Empty(events);
        Reply<SenderWalletRefunded>(replies);
        Assert.Equal(100m, sender.Balance);
    }

    [Theory]
    [InlineData("missing", "WALLET_NOT_FOUND")]
    [InlineData("no-debit", "DEBIT_NOT_FOUND")]
    [InlineData("amount", "AMOUNT_MISMATCH")]
    [InlineData("currency", "CURRENCY_MISMATCH")]
    public void Refund_that_cannot_be_applied_replies_refund_failed(string scenario, string expectedCode)
    {
        Guid user = Guid.NewGuid();
        Guid tx = Guid.NewGuid();
        LedgerWallet.LedgerWallet.Models.Write.Wallet sender = TestHelpers.OpenWallet(user, 100m);
        if (scenario != "no-debit")
            sender.ApplyAll(WalletTransferHandlers.Handle(Debit(sender, user, tx), sender).Item1);

        RefundSenderWallet cmd = scenario switch
        {
            "amount" => Refund(sender, tx, amount: 10m),
            "currency" => Refund(sender, tx, currency: "EUR"),
            _ => Refund(sender, tx)
        };

        (Events events, OutgoingMessages replies) =
            WalletTransferHandlers.Handle(cmd, scenario == "missing" ? null : sender);

        Assert.Empty(events);
        Assert.Equal(expectedCode, Reply<SenderWalletRefundFailed>(replies).ReasonCode);
    }

    // ---------------- reconciliation + fencing ----------------

    [Fact]
    public void Status_reports_applied_debit_without_writing()
    {
        Guid user = Guid.NewGuid();
        Guid tx = Guid.NewGuid();
        LedgerWallet.LedgerWallet.Models.Write.Wallet sender = TestHelpers.OpenWallet(user, 100m);
        sender.ApplyAll(WalletTransferHandlers.Handle(Debit(sender, user, tx), sender).Item1);

        (Events events, OutgoingMessages replies) =
            WalletTransferHandlers.Handle(Query(sender, tx, WalletOperationKind.Debit), sender);

        Assert.Empty(events);
        WalletOperationStatusResult result = Reply<WalletOperationStatusResult>(replies);
        Assert.Equal(WalletOperationStatus.Applied, result.Status);
        Assert.Equal(Saga, result.SagaId);
        Assert.Equal(tx, result.TransactionId);
    }

    [Theory]
    [InlineData(WalletOperationKind.Debit)]
    [InlineData(WalletOperationKind.Credit)]
    public void Status_not_found_writes_a_fence_in_the_same_decision(WalletOperationKind kind)
    {
        LedgerWallet.LedgerWallet.Models.Write.Wallet wallet = TestHelpers.OpenWallet(Guid.NewGuid(), 100m);
        Guid tx = Guid.NewGuid();

        (Events events, OutgoingMessages replies) =
            WalletTransferHandlers.Handle(Query(wallet, tx, kind), wallet);

        WalletOperationCancelled fence = Assert.IsType<WalletOperationCancelled>(Assert.Single(events));
        Assert.Equal(kind, fence.Kind);
        Assert.Equal(tx, fence.TransactionId);
        Assert.Equal(WalletOperationStatus.NotFound, Reply<WalletOperationStatusResult>(replies).Status);
    }

    [Fact]
    public void Repeated_status_query_does_not_write_a_second_fence()
    {
        LedgerWallet.LedgerWallet.Models.Write.Wallet wallet = TestHelpers.OpenWallet(Guid.NewGuid(), 100m);
        Guid tx = Guid.NewGuid();
        wallet.ApplyAll(WalletTransferHandlers.Handle(Query(wallet, tx, WalletOperationKind.Debit), wallet).Item1);

        (Events events, OutgoingMessages replies) =
            WalletTransferHandlers.Handle(Query(wallet, tx, WalletOperationKind.Debit), wallet);

        Assert.Empty(events);
        Assert.Equal(WalletOperationStatus.NotFound, Reply<WalletOperationStatusResult>(replies).Status);
    }

    [Fact]
    public void Late_debit_after_fence_is_rejected_and_never_applied()
    {
        Guid user = Guid.NewGuid();
        Guid tx = Guid.NewGuid();
        LedgerWallet.LedgerWallet.Models.Write.Wallet sender = TestHelpers.OpenWallet(user, 100m);
        sender.ApplyAll(WalletTransferHandlers.Handle(Query(sender, tx, WalletOperationKind.Debit), sender).Item1);

        (Events events, OutgoingMessages replies) = WalletTransferHandlers.Handle(Debit(sender, user, tx), sender);

        Assert.Empty(events);
        Assert.Equal("OPERATION_CANCELLED", Reply<SenderDebitFailed>(replies).ReasonCode);
        Assert.Equal(100m, sender.Balance);
    }

    [Fact]
    public void Late_credit_after_fence_is_rejected_and_never_applied()
    {
        LedgerWallet.LedgerWallet.Models.Write.Wallet receiver = TestHelpers.OpenWallet(Guid.NewGuid(), 0m);
        Guid tx = Guid.NewGuid();
        receiver.ApplyAll(WalletTransferHandlers.Handle(Query(receiver, tx, WalletOperationKind.Credit), receiver).Item1);

        (Events events, OutgoingMessages replies) = WalletTransferHandlers.Handle(Credit(receiver, tx), receiver);

        Assert.Empty(events);
        Assert.Equal("OPERATION_CANCELLED", Reply<ReceiverCreditFailed>(replies).ReasonCode);
        Assert.Equal(0m, receiver.Balance);
    }

    [Fact]
    public void Status_for_missing_wallet_is_not_found_without_events()
    {
        LedgerWallet.LedgerWallet.Models.Write.Wallet ghost = TestHelpers.OpenWallet(Guid.NewGuid(), 0m);

        (Events events, OutgoingMessages replies) =
            WalletTransferHandlers.Handle(Query(ghost, Guid.NewGuid(), WalletOperationKind.Debit), null);

        Assert.Empty(events);
        Assert.Equal(WalletOperationStatus.NotFound, Reply<WalletOperationStatusResult>(replies).Status);
    }

    [Fact]
    public void Refund_status_is_applied_once_refunded_and_unknown_otherwise()
    {
        Guid user = Guid.NewGuid();
        Guid tx = Guid.NewGuid();
        LedgerWallet.LedgerWallet.Models.Write.Wallet sender = TestHelpers.OpenWallet(user, 100m);
        sender.ApplyAll(WalletTransferHandlers.Handle(Debit(sender, user, tx), sender).Item1);

        OutgoingMessages before = WalletTransferHandlers.Handle(Query(sender, tx, WalletOperationKind.Refund), sender).Item2;
        sender.ApplyAll(WalletTransferHandlers.Handle(Refund(sender, tx), sender).Item1);
        OutgoingMessages after = WalletTransferHandlers.Handle(Query(sender, tx, WalletOperationKind.Refund), sender).Item2;

        Assert.Equal(WalletOperationStatus.Unknown, Reply<WalletOperationStatusResult>(before).Status);
        Assert.Equal(WalletOperationStatus.Applied, Reply<WalletOperationStatusResult>(after).Status);
    }
}