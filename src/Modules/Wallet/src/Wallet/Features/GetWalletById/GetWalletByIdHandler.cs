using BuildingBlocks.Core.Result;
using Marten;
using Wallet.Wallet.Features.Shared.Errors;
using Wallet.Wallet.Models.Read;
using Wolverine.Marten;

namespace Wallet.Wallet.Features.GetWalletById;

/// <summary>
/// Handles <see cref="GetWalletByIdQuery"/> by loading the wallet read model.
/// </summary>
[MartenStore(typeof(IWalletStore))]
public static class GetWalletByIdHandler
{
    /// <summary>
    /// Loads a wallet by its identifier.
    /// </summary>
    /// <returns>
    /// A successful result containing the wallet, or a failure with <see cref="WalletErrors.NotFound"/>
    /// when no wallet exists with the given identifier.
    /// </returns>
    public static async Task<Result<GetWalletByIdResponse>> Handle(
        GetWalletByIdQuery query,
        IDocumentSession session,
        CancellationToken ct)
    {
        WalletReadModel? wallet = await session.LoadAsync<WalletReadModel>(query.WalletId, ct);

        if (wallet is null)
            return Result.Failure<GetWalletByIdResponse>(WalletErrors.NotFound);

        return Result.Success(GetWalletByIdResponse.From(wallet));
    }
}