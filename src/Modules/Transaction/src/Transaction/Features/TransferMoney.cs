using BuildingBlocks.Core.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Transaction.Transaction.Models.Write;
using Wolverine.Http;
using Wolverine.Marten;

namespace Transaction.Transaction.Features;

[MartenStore(typeof(ITransactionStore))]
public static class TransferMoney
{
    public sealed record TransferMoneyCommand(
        Guid SenderWalletId,
        Guid ReceiverWalletId,
        decimal Amount,
        string Currency,
        string? Note = null);

    public static ProblemDetails Validate(TransferMoneyCommand command)
    {
        if (command.SenderWalletId == Guid.Empty)
            return Problem("Sender Wallet is required.");

        if (command.ReceiverWalletId == Guid.Empty)
            return Problem("Receiver Wallet is required.");

        if (command.SenderWalletId == command.ReceiverWalletId)
            return Problem("Self-transfer is not allowed.");

        if (command.Amount <= 0)
            return Problem("Amount must be greater than zero.");

        if (decimal.Round(command.Amount, 2) != command.Amount)
            return Problem("Amount supports at most 2 decimal places.");

        if (string.IsNullOrWhiteSpace(command.Currency))
            return Problem("Currency is required.");

        string currency = command.Currency.Trim();

        if (currency.Length != 3 || !currency.All(char.IsAsciiLetter))
            return Problem("Currency must be a valid three-letter code.");

        if (command.Note?.Length > 500)
            return Problem("Note is too long.");

        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/p2p-transfer")]
    [MartenStore(typeof(ITransactionStore))]
    public static async Task<(CreationResponse, IStartStream, StartTransaction)> Post(
        TransferMoneyCommand command,
        ICurrentUserProvider currentUser,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken ct)
    {
        Guid userId = await currentUser.GetCurrentUserIdAsync(ct)
                      ?? throw new UnauthorizedAccessException("User not authorized");

        string currency = command.Currency.Trim().ToUpperInvariant();

        string? normalizedKey = string.IsNullOrWhiteSpace(idempotencyKey) ? null : idempotencyKey.Trim();

        // With a client key the id is deterministic, so a retried request targets the same
        // stream id and Marten rejects the duplicate start instead of creating a second transaction.
        Guid transactionId = normalizedKey is null
            ? Guid.NewGuid()
            : TransactionIds.FromIdempotencyKey(userId, normalizedKey);

        // todo: add explicit currency overflow parsing.

        TransactionInitiated transaction = new(
            TransactionId: transactionId,
            TransactionType.P2PTransfer,
            SenderWalletId: command.SenderWalletId,
            ReceiverWalletId: command.ReceiverWalletId,
            SenderUserId: userId,
            Amount: command.Amount,
            Currency: currency,
            IdempotencyKey: normalizedKey ?? transactionId.ToString(),
            Note: command.Note,
            At: DateTime.UtcNow);

        IStartStream startTransaction = MartenOps.StartStream<PaymentTransaction>(transactionId, transaction);

        StartTransaction startSaga = new(
            SagaId: Guid.NewGuid(),
            TransactionId: transactionId,
            SenderWalletId: command.SenderWalletId,
            ReceiverWalletId: command.ReceiverWalletId,
            SenderUserId: userId,
            Amount: command.Amount,
            Currency: transaction.Currency,
            Note: command.Note);

        return (new CreationResponse($"/api/transactions/{transactionId}"), startTransaction, startSaga);
    }

    private static ProblemDetails Problem(string detail) => new()
    {
        Status = StatusCodes.Status400BadRequest,
        Title = "Invalid transfer request",
        Detail = detail
    };
}