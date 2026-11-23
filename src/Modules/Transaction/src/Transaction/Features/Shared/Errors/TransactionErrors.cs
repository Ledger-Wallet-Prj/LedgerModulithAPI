using BuildingBlocks.Core.Result;

namespace Transaction.Transaction.Features.Shared.Errors;

internal static class TransactionErrors
{
    /// <summary>
    /// The requested transaction does not exist.
    /// </summary>
    public static readonly Error NotFound =
        new("Transaction.NotFound", "Transaction not found.", ErrorType.NotFound);

}