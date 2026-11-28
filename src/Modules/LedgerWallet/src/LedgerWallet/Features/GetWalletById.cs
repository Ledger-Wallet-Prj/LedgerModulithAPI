using BuildingBlocks.Authorization;
using LedgerWallet.LedgerWallet.Models.Read;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;
using Wolverine.Marten;
using Wolverine.Persistence;

namespace LedgerWallet.LedgerWallet.Features;

public static class GetWalletEndpoint
{
    public static ProblemDetails Validate(Guid walletId)
    {
        if (walletId == Guid.Empty)
        {
            return new ProblemDetails
            {
                Title = "Invalid wallet id",
                Detail = "walletId must be a non-empty GUID.",
                Status = StatusCodes.Status400BadRequest
            };
        }

        return WolverineContinue.NoProblems;
    }

    [Tags("Wallets")]
    [EndpointSummary("Get wallet by Id")]
    [Authorize(Policy = AppPolicies.Authenticated)]
    [MartenStore(typeof(IWalletStore))]
    [WolverineGet("/{walletId}")]
    [ProducesResponseType(typeof(WalletReadModel), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public static WalletReadModel Get(
        [ReadAggregate("walletId", OnMissing = OnMissing.ProblemDetailsWith404, MissingMessage = "Wallet {0} was not found")]
        WalletReadModel wallet) => wallet;
}