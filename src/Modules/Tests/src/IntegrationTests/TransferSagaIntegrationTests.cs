using BuildingBlocks.Core.Events.SagaContracts;
using LedgerWallet.LedgerWallet.Features;
using Marten;
using Microsoft.Extensions.Logging;
using Transaction.Transaction.Features;
using Transaction.Transaction.Models.Write;
using Wolverine;
using Wolverine.Marten;
using Xunit;

namespace Tests.IntegrationTests;

/// <summary>
/// Wires the real saga to the real wallet handlers through an in-memory message pump.
/// Messages with no handler land in <see cref="Unhandled"/>; messages for a saga that already
/// completed (deleted in production) land in <see cref="Late"/>.
/// </summary>
public class TransferSagaIntegrationTests
{
    private sealed class Harness
    {
        private readonly Queue<object> _queue = new();
        private readonly List<object> _held = new();
        private readonly ILogger<TransferMoneySaga> _log = TestHelpers.SagaLog;

        public readonly Dictionary<Guid, LedgerWallet.LedgerWallet.Models.Write.Wallet> Wallets = new();
        public readonly List<object> Unhandled = new();
        public readonly List<object> Late = new();
        public readonly IDocumentSession Session = TestHelpers.NewSession();
        public TransferMoneySaga Saga = null!;
        public Guid SagaId;

        /// <summary>Wallet replies matching this predicate are lost (simulates a dropped reply).</summary>
        public Func<object, bool>? DropReplyWhen;

        /// <summary>Messages matching this predicate are delayed in flight until <see cref="ReleaseHeld"/>.</summary>
        public Func<object, bool>? HoldWhen;

        public LedgerWallet.LedgerWallet.Models.Write.Wallet OpenWallet(Guid owner, decimal balance)
        {
            LedgerWallet.LedgerWallet.Models.Write.Wallet w = TestHelpers.OpenWallet(owner, balance);
            Wallets[w.Id] = w;
            return w;
        }

        public void StartTransfer(StartTransaction start)
        {
            SagaId = start.SagaId;
            (TransferMoneySaga saga, OutgoingMessages outgoing) = TransferMoneySaga.Start(start, _log);
            Saga = saga;
            Enqueue(outgoing);
            Pump();
        }

        public void FireTimeout()
        {
            if (Saga.IsCompleted()) return; // a real timer would hit NotFound
            Enqueue(Saga.Handle(new TransactionTimeout(SagaId), Session, _log));
            Pump();
        }

        public void ReleaseHeld()
        {
            HoldWhen = null;
            Enqueue(_held.ToList());
            _held.Clear();
            Pump();
        }

        private void Enqueue(IEnumerable<object> messages)
        {
            foreach (object m in messages) _queue.Enqueue(m);
        }

        private void Pump()
        {
            int guard = 0;
            while (_queue.TryDequeue(out object? message))
            {
                if (++guard > 200) throw new InvalidOperationException("Message loop detected.");
                Dispatch(message);
            }
        }

        private void Finish(Events events, LedgerWallet.LedgerWallet.Models.Write.Wallet? wallet, OutgoingMessages replies)
        {
            wallet?.ApplyAll(events);
            Enqueue(replies.Where(r => DropReplyWhen?.Invoke(r) != true));
        }

        private void ToSaga(object message, Func<OutgoingMessages> handle)
        {
            if (Saga.IsCompleted())
            {
                Late.Add(message);
                return;
            }

            Enqueue(handle());
        }

        private void Dispatch(object message)
        {
            if (HoldWhen?.Invoke(message) == true)
            {
                _held.Add(message);
                return;
            }

            switch (message)
            {
                case TransactionTimeout:
                    break; // timers are fired explicitly with FireTimeout()

                // ---- wallet side ----
                case DebitSenderWallet cmd:
                {
                    LedgerWallet.LedgerWallet.Models.Write.Wallet? w = Wallets.GetValueOrDefault(cmd.SenderWalletId);
                    (Events events, OutgoingMessages replies) = WalletTransferHandlers.Handle(cmd, w);
                    Finish(events, w, replies);
                    break;
                }
                case CreditReceiverWallet cmd:
                {
                    LedgerWallet.LedgerWallet.Models.Write.Wallet? w = Wallets.GetValueOrDefault(cmd.ReceiverWalletId);
                    (Events events, OutgoingMessages replies) = WalletTransferHandlers.Handle(cmd, w);
                    Finish(events, w, replies);
                    break;
                }
                case RefundSenderWallet cmd:
                {
                    LedgerWallet.LedgerWallet.Models.Write.Wallet? w = Wallets.GetValueOrDefault(cmd.SenderWalletId);
                    (Events events, OutgoingMessages replies) = WalletTransferHandlers.Handle(cmd, w);
                    Finish(events, w, replies);
                    break;
                }
                case GetWalletOperationStatus query:
                {
                    LedgerWallet.LedgerWallet.Models.Write.Wallet? w = Wallets.GetValueOrDefault(query.WalletId);
                    (Events events, OutgoingMessages replies) = WalletTransferHandlers.Handle(query, w);
                    Finish(events, w, replies);
                    break;
                }

                // ---- saga side ----
                case SenderWalletDebited m: ToSaga(m, () => Saga.Handle(m, Session, _log)); break;
                case SenderDebitFailed m: ToSaga(m, () => Saga.Handle(m, Session, _log)); break;
                case ReceiverWalletCredited m: ToSaga(m, () => Saga.Handle(m, Session, _log)); break;
                case ReceiverCreditFailed m: ToSaga(m, () => Saga.Handle(m, Session, _log)); break;
                case WalletOperationStatusResult m: ToSaga(m, () => Saga.Handle(m, Session, _log)); break;
                case SenderWalletRefundFailed m: ToSaga(m, () => Saga.Handle(m, _log)); break;
                case SenderWalletRefunded m:
                    ToSaga(m, () =>
                    {
                        Saga.Handle(m, Session, _log);
                        return new OutgoingMessages();
                    });
                    break;

                default:
                    Unhandled.Add(message);
                    break;
            }
        }
    }

    private static StartTransaction Start(Guid user, Guid sender, Guid receiver, decimal amount) =>
        new(Guid.NewGuid(), Guid.NewGuid(), sender, receiver, user, amount, "USD", null);

    [Fact]
    public void Happy_path_moves_money_and_completes()
    {
        Harness h = new();
        Guid user = Guid.NewGuid();
        LedgerWallet.LedgerWallet.Models.Write.Wallet sender = h.OpenWallet(user, 100m);
        LedgerWallet.LedgerWallet.Models.Write.Wallet receiver = h.OpenWallet(Guid.NewGuid(), 10m);

        h.StartTransfer(Start(user, sender.Id, receiver.Id, 25m));

        Assert.Equal(75m, sender.Balance);
        Assert.Equal(35m, receiver.Balance);
        Assert.Single(h.Session.AppendedEvents<TransactionCompleted>());
        Assert.True(h.Saga.IsCompleted());
        Assert.Empty(h.Unhandled);
    }

    [Fact]
    public void Insufficient_funds_fails_without_touching_balances()
    {
        Harness h = new();
        Guid user = Guid.NewGuid();
        LedgerWallet.LedgerWallet.Models.Write.Wallet sender = h.OpenWallet(user, 5m);
        LedgerWallet.LedgerWallet.Models.Write.Wallet receiver = h.OpenWallet(Guid.NewGuid(), 10m);

        h.StartTransfer(Start(user, sender.Id, receiver.Id, 25m));

        Assert.Equal(5m, sender.Balance);
        Assert.Equal(10m, receiver.Balance);
        Assert.Equal("INSUFFICIENT_FUNDS", Assert.Single(h.Session.AppendedEvents<TransactionFailed>()).ReasonCode);
        Assert.True(h.Saga.IsCompleted());
    }

    [Fact]
    public void Wrong_owner_is_rejected_by_the_wallet()
    {
        Harness h = new();
        LedgerWallet.LedgerWallet.Models.Write.Wallet sender = h.OpenWallet(Guid.NewGuid(), 100m);
        LedgerWallet.LedgerWallet.Models.Write.Wallet receiver = h.OpenWallet(Guid.NewGuid(), 0m);

        h.StartTransfer(Start(Guid.NewGuid(), sender.Id, receiver.Id, 10m));

        Assert.Equal(100m, sender.Balance);
        Assert.Equal("NOT_WALLET_OWNER", Assert.Single(h.Session.AppendedEvents<TransactionFailed>()).ReasonCode);
    }

    [Fact]
    public void Missing_receiver_refunds_sender_and_completes_saga()
    {
        Harness h = new();
        Guid user = Guid.NewGuid();
        LedgerWallet.LedgerWallet.Models.Write.Wallet sender = h.OpenWallet(user, 100m);

        h.StartTransfer(Start(user, sender.Id, Guid.NewGuid(), 25m));

        Assert.Equal(100m, sender.Balance);
        Assert.Single(h.Session.AppendedEvents<RefundIssued>());
        Assert.Equal("RECEIVER_WALLET_NOT_FOUND", Assert.Single(h.Session.AppendedEvents<TransactionFailed>()).ReasonCode);
        Assert.True(h.Saga.IsCompleted());
        Assert.Empty(h.Unhandled);
    }

    [Fact]
    public void Lost_debit_reply_is_reconciled_and_sender_refunded()
    {
        Harness h = new();
        Guid user = Guid.NewGuid();
        LedgerWallet.LedgerWallet.Models.Write.Wallet sender = h.OpenWallet(user, 100m);
        LedgerWallet.LedgerWallet.Models.Write.Wallet receiver = h.OpenWallet(Guid.NewGuid(), 0m);

        h.DropReplyWhen = r => r is SenderWalletDebited;
        h.StartTransfer(Start(user, sender.Id, receiver.Id, 25m));
        Assert.Equal(75m, sender.Balance); // debit applied, reply lost

        h.DropReplyWhen = null;
        h.FireTimeout();

        Assert.Equal(100m, sender.Balance);
        Assert.Equal(0m, receiver.Balance);
        Assert.Single(h.Session.AppendedEvents<RefundIssued>());
        Assert.Single(h.Session.AppendedEvents<TransactionExpired>());
        Assert.True(h.Saga.IsCompleted());
        Assert.Empty(h.Unhandled);
    }

    [Fact]
    public void Lost_credit_reply_is_reconciled_and_transfer_completes()
    {
        Harness h = new();
        Guid user = Guid.NewGuid();
        LedgerWallet.LedgerWallet.Models.Write.Wallet sender = h.OpenWallet(user, 100m);
        LedgerWallet.LedgerWallet.Models.Write.Wallet receiver = h.OpenWallet(Guid.NewGuid(), 0m);

        h.DropReplyWhen = r => r is ReceiverWalletCredited;
        h.StartTransfer(Start(user, sender.Id, receiver.Id, 25m));
        Assert.Equal(25m, receiver.Balance); // credit applied, reply lost
        Assert.False(h.Saga.IsCompleted());

        h.DropReplyWhen = null;
        h.FireTimeout();

        Assert.Equal(75m, sender.Balance);
        Assert.Equal(25m, receiver.Balance);
        Assert.Single(h.Session.AppendedEvents<TransactionCompleted>());
        Assert.Empty(h.Session.AppendedEvents<RefundIssued>());
        Assert.True(h.Saga.IsCompleted());
    }

    [Fact]
    public void Debit_still_in_flight_when_saga_expires_is_fenced_and_never_applied()
    {
        Harness h = new();
        Guid user = Guid.NewGuid();
        LedgerWallet.LedgerWallet.Models.Write.Wallet sender = h.OpenWallet(user, 100m);
        LedgerWallet.LedgerWallet.Models.Write.Wallet receiver = h.OpenWallet(Guid.NewGuid(), 0m);

        h.HoldWhen = m => m is DebitSenderWallet; // the debit command is stuck in a queue
        h.StartTransfer(Start(user, sender.Id, receiver.Id, 25m));

        h.FireTimeout(); // status query is answered NotFound AND fenced -> saga expires
        Assert.True(h.Saga.IsCompleted());
        Assert.Single(h.Session.AppendedEvents<TransactionExpired>());

        h.ReleaseHeld(); // the stale debit finally arrives

        Assert.Equal(100m, sender.Balance); // money was NOT taken
        Assert.Equal(0m, receiver.Balance);
        SenderDebitFailed late = Assert.IsType<SenderDebitFailed>(Assert.Single(h.Late));
        Assert.Equal("OPERATION_CANCELLED", late.ReasonCode);
        Assert.Empty(h.Unhandled);
    }

    [Fact]
    public void Credit_still_in_flight_when_saga_refunds_is_fenced_and_never_applied()
    {
        Harness h = new();
        Guid user = Guid.NewGuid();
        LedgerWallet.LedgerWallet.Models.Write.Wallet sender = h.OpenWallet(user, 100m);
        LedgerWallet.LedgerWallet.Models.Write.Wallet receiver = h.OpenWallet(Guid.NewGuid(), 0m);

        h.HoldWhen = m => m is CreditReceiverWallet; // debit lands, credit gets stuck
        h.StartTransfer(Start(user, sender.Id, receiver.Id, 25m));
        Assert.Equal(75m, sender.Balance);

        h.FireTimeout(); // credit status NotFound + fence -> refund -> expired
        Assert.True(h.Saga.IsCompleted());
        Assert.Equal(100m, sender.Balance);
        Assert.Single(h.Session.AppendedEvents<TransactionExpired>());

        h.ReleaseHeld(); // the stale credit finally arrives

        Assert.Equal(0m, receiver.Balance); // no money created
        Assert.Equal(100m, sender.Balance);
        ReceiverCreditFailed late = Assert.IsType<ReceiverCreditFailed>(Assert.Single(h.Late));
        Assert.Equal("OPERATION_CANCELLED", late.ReasonCode);
    }
}