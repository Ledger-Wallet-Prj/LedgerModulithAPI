using BuildingBlocks.Core.Security;
using Marten;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Transaction.Transaction.Models.Read;
using Wolverine.Http;
using Wolverine.Marten;

namespace Transaction.Transaction.Features;

[MartenStore(typeof(ITransactionStore))]
public static class GetTransactionEndpoint
{
    [Tags("Transaction")]
    [EndpointSummary("Get the transaction")]
    [WolverineGet("/{transactionId}")]
    [Authorize]
    public static async Task<IResult> Get(
        Guid transactionId,
        ICurrentUserProvider currentUser,
        IDocumentSession session,
        CancellationToken ct)
    {
        Guid userId = await currentUser.GetCurrentUserIdAsync(ct)
                      ?? throw new UnauthorizedAccessException("User not authorized");

        TransactionReadModel? transaction = await session.LoadAsync<TransactionReadModel>(transactionId, ct);

        // 404 for other users' transactions, so IDs aren't confirmed to exist
        return transaction is null || transaction.SenderUserId != userId
            ? Results.NotFound()
            : Results.Ok(transaction);
    }
}