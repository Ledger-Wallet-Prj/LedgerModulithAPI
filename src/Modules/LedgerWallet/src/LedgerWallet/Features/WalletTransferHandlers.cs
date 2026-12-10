using BuildingBlocks.Core.Events.SagaContracts;
using LedgerWallet.LedgerWallet.Models.Write;
using Wolverine;
using Wolverine.Marten;

namespace LedgerWallet.LedgerWallet.Features;

[MartenStore(typeof(IWalletStore))]
public static class WalletTransferHandlers
{
    //* Step 1: Debit the sender wallet.
    /// <summary>
    /// Debits the sender wallet after validating in order: wallet existence, idempotency for <c>TransactionId</c>,
    /// ownership by the requesting user, active status, matching currency, and sufficient balance.
    /// </summary>
    public static (Events, OutgoingMessages) Handle(
        DebitSenderWallet command,
        [WriteAggregate(nameof(DebitSenderWallet.SenderWalletId), Required = false)]
        Wallet? wallet)
    {
        if (wallet is null)
            return DebitFailed(command, "SENDER_WALLET_NOT_FOUND", "Sender wallet not found.");

        if (command.SagaId == Guid.Empty ||
            command.TransactionId == Guid.Empty ||
            command.SenderWalletId == Guid.Empty ||
            command.ReceiverWalletId == Guid.Empty ||
            command.SenderUserId == Guid.Empty)
            return DebitFailed(command, "INVALID_REQUEST", "Invalid transfer identifiers.");

        if (command.SenderWalletId == command.ReceiverWalletId)
            return DebitFailed(command, "SELF_TRANSFER", "Sender and receiver wallets must differ.");

        if (command.Amount <= 0 || decimal.Round(command.Amount, 2) != command.Amount)
            return DebitFailed(command, "INVALID_AMOUNT", "Invalid transfer amount.");

        if (string.IsNullOrWhiteSpace(command.Currency) || command.Currency.Trim().Length != 3 ||
            !command.Currency.Trim().All(char.IsAsciiLetter))
            return DebitFailed(command, "INVALID_CURRENCY", "Invalid currency.");

        if (!wallet.IsOwnedBy(command.SenderUserId))
            return DebitFailed(command, "NOT_WALLET_OWNER", "Sender wallet does not belong to the user.");

        if (!string.Equals(wallet.Currency.Trim(), command.Currency.Trim(), StringComparison.OrdinalIgnoreCase))
            return DebitFailed(command, "CURRENCY_MISMATCH", "Currency does not match the sender wallet.");

        // Idempotency: same transaction must have the same amount.
        if (wallet.DebitedAmounts.TryGetValue(command.TransactionId, out decimal originalAmount))
        {
            if (originalAmount != command.Amount)
                return DebitFailed(command, "IDEMPOTENCY_CONFLICT",
                    "Transaction was previously processed with a different amount.");

            return (new Events(), Reply(new SenderWalletDebited(command.SagaId)));
        }

        if (wallet.DebitedTransactions.Contains(command.TransactionId))
            return (new Events(), Reply(new SenderWalletDebited(command.SagaId))); // duplicate

        if (!wallet.IsActive)
            return DebitFailed(command, "SENDER_WALLET_NOT_ACTIVE", $"Sender wallet is {wallet.Status}.");

        if (wallet.Balance < command.Amount)
            return DebitFailed(command, "INSUFFICIENT_FUNDS", "Insufficient balance.");

        Events events =
        [
            new WalletDebited(
                WalletId: wallet.Id,
                ReceiverWalletId: command.ReceiverWalletId,
                TransactionId: command.TransactionId,
                Amount: command.Amount,
                DebitedAt: command.DebitedAt)
        ];

        return (events, Reply(new SenderWalletDebited(command.SagaId)));
    }

    //* Step 2: Credit the receiver wallet.
    /// <summary>
    /// Credits the receiver wallet after validating wallet existence, idempotency for <c>TransactionId</c>,
    /// active status, and matching currency. A failure triggers a sender refund in the saga.
    /// </summary>
    public static (Events, OutgoingMessages) Handle(
        CreditReceiverWallet command,
        [WriteAggregate(nameof(CreditReceiverWallet.ReceiverWalletId), Required = false)]
        Wallet? wallet)
    {
        if (wallet is null)
            return CreditFailed(command, "RECEIVER_WALLET_NOT_FOUND", "Receiver wallet not found.");

        if (command.SagaId == Guid.Empty || command.TransactionId == Guid.Empty || command.SenderWalletId == Guid.Empty)
            return CreditFailed(command, "INVALID_REQUEST", "Invalid transfer identifiers.");

        if (command.ReceiverWalletId == command.SenderWalletId)
            return CreditFailed(command, "SELF_TRANSFER_NOT_ALLOWED", "Sender and receiver wallets must be different.");

        if (command.Amount <= 0)
            return CreditFailed(command, "INVALID_AMOUNT", "Credit amount must be greater than zero.");

        if (!string.Equals(wallet.Currency, command.Currency, StringComparison.OrdinalIgnoreCase))
            return CreditFailed(command, "CURRENCY_MISMATCH", "Currency does not match the receiver wallet.");

        if (wallet.CreditedTransactions.Contains(command.TransactionId))
            return (new Events(), Reply(new ReceiverWalletCredited(command.SagaId))); // duplicate

        if (wallet.CreditedAmounts.TryGetValue(command.TransactionId, out decimal originalAmount))
        {
            if (originalAmount != command.Amount)
                return CreditFailed(command, "IDEMPOTENCY_CONFLICT",
                    "Transaction was previously credited with a different amount.");

            return (new Events(), Reply(new ReceiverWalletCredited(command.SagaId)));
        }

        if (!wallet.IsActive)
            return CreditFailed(command, "RECEIVER_WALLET_NOT_ACTIVE", $"Receiver wallet is {wallet.Status}.");

        if (wallet.Balance > decimal.MaxValue - command.Amount)
            return CreditFailed(command, "BALANCE_OVERFLOW", "Receiver balance limit exceeded.");
        
        Events events =
        [
            new WalletCredited(
                WalletId: wallet.Id,
                SenderWalletId: command.SenderWalletId,
                TransactionId: command.TransactionId,
                Amount: command.Amount,
                CreditedAt: command.CreditedAt)
        ];

        return (events, Reply(new ReceiverWalletCredited(command.SagaId)));
    }

    //* Refund the sender wallet.
    /// <summary>
    /// Refunds the sender wallet only if a debit for the transaction was applied and not yet refunded;
    /// no-ops otherwise. Fire-and-forget compensation with no reply.
    /// </summary>
    public static Events Handle(
        RefundSenderWallet command,
        [WriteAggregate(nameof(RefundSenderWallet.SenderWalletId), Required = false)]
        Wallet? wallet)
    {
        Events events = [];

        if (wallet is null)
            return events;

        if (command.TransactionId == Guid.Empty || command.Amount <= 0)
            return events;

        if (!wallet.DebitedAmounts.TryGetValue(command.TransactionId, out decimal originalDebit))
            return events;

        if (originalDebit != command.Amount)
            return events;

        if (!string.Equals(wallet.Currency, command.Currency, StringComparison.OrdinalIgnoreCase))
            return events;

        if (wallet.RefundedTransactions.Contains(command.TransactionId))
            return events;

        events.Add(new WalletDebitRefunded(
            WalletId: wallet.Id,
            TransactionId: command.TransactionId,
            Amount: command.Amount,
            Reason: command.Reason,
            RefundedAt: command.RefundedAt));

        return events;
    }

    // --- helpers ---------------------------------------------------------------

    private static OutgoingMessages Reply(object message) => [message];

    private static (Events, OutgoingMessages) DebitFailed(DebitSenderWallet command, string code, string reason) =>
        (new Events(), Reply(new SenderDebitFailed(command.SagaId, code, reason)));

    private static (Events, OutgoingMessages) CreditFailed(CreditReceiverWallet command, string code, string reason) =>
        (new Events(), Reply(new ReceiverCreditFailed(command.SagaId, code, reason)));
}