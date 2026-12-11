using BuildingBlocks.Core.Security;
using Marten;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Transaction.Transaction.Exceptions;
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
    
    /// <summary>
    /// Replay protection: a retry with the same Idempotency-Key returns the original transaction (200)
    /// or 409 if the body differs. A truly concurrent duplicate is caught by the stream-id collision
    /// (see <see cref="IdempotencyConflictExceptionHandler"/>).
    /// </summary>
    public static async Task<IResult> BeforeAsync(
        TransferMoneyCommand command,
        ICurrentUserProvider currentUser,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        IDocumentSession session,
        CancellationToken ct)
    {
        string? key = NormalizeKey(idempotencyKey);
        if (key is null)
            return WolverineContinue.Result();

        Guid userId = await currentUser.GetCurrentUserIdAsync(ct)
                      ?? throw new UnauthorizedAccessException("User not authorized");

        Guid transactionId = TransactionIds.FromIdempotencyKey(userId, key);

        PaymentTransaction? existing = await session.Events.AggregateStreamAsync<PaymentTransaction>(transactionId, token: ct);
        if (existing is null)
            return WolverineContinue.Result();

        bool sameRequest =
            existing.SenderWalletId == command.SenderWalletId &&
            existing.ReceiverWalletId == command.ReceiverWalletId &&
            existing.Amount == command.Amount &&
            string.Equals(existing.Currency, command.Currency.Trim(), StringComparison.OrdinalIgnoreCase);

        if (!sameRequest)
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Idempotency key reused",
                detail: "This Idempotency-Key was already used with a different request.");

        return Results.Ok(new { transactionId, location = $"/api/transactions/{transactionId}" });
    }

    [Tags("Transaction")]
    [EndpointSummary("Transfer fund from one wallet to another wallet")]
    [WolverinePost("/p2p-transfer")]
    [Authorize]
    public static async Task<(AcceptResponse, IStartStream, StartTransaction)> Post(
        TransferMoneyCommand command,
        ICurrentUserProvider currentUser,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        ILogger<TransferMoneyCommand> logger,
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
        
        logger.LogTrace("Transaction {TransactionId} started", transactionId);

        StartTransaction startSaga = new(
            SagaId: Guid.NewGuid(),
            TransactionId: transactionId,
            SenderWalletId: command.SenderWalletId,
            ReceiverWalletId: command.ReceiverWalletId,
            SenderUserId: userId,
            Amount: command.Amount,
            Currency: transaction.Currency,
            Note: command.Note);
        
        logger.LogTrace("Saga {SagaId} started", startSaga.SagaId);

        return (new AcceptResponse($"/api/transactions/{transactionId}"), startTransaction, startSaga);
    }

    private static string? NormalizeKey(string? key) => string.IsNullOrWhiteSpace(key) ? null : key.Trim();
    
    private static ProblemDetails Problem(string detail) => new()
    {
        Status = StatusCodes.Status400BadRequest,
        Title = "Invalid transfer request",
        Detail = detail
    };
}