using BuildingBlocks.Core.Result;
using BuildingBlocks.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Wallet.Wallet.Features.Shared.Routes;
using Wolverine;

namespace Wallet.Wallet.Features.GetWalletById;

/// <summary>
/// Maps the endpoint that returns a single wallet by its identifier.
/// </summary>
public sealed class GetWalletByIdEndpoint : IMinimalEndpoint
{
    public IEndpointRouteBuilder MapEndpoint(IEndpointRouteBuilder builder)
    {
        WalletRouteGroup.Map(builder).MapGet("/{walletId:guid}", 
                async (Guid walletId, IMessageBus bus, CancellationToken ct) =>
                {
                    Result<GetWalletByIdResponse> result =
                        await bus.InvokeAsync<Result<GetWalletByIdResponse>>(new GetWalletByIdQuery(walletId), ct);

                    return result.Match(
                        onSuccess: Results.Ok,
                        onFailure: ErrorHttpExtensions.ToProblem);
                })
            .WithName("GetWalletById")
            .WithSummary("Get a wallet by ID")
            .Produces<GetWalletByIdResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return builder;
    }
}