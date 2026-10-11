using BuildingBlocks.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Wolverine;

namespace Wallet.Wallet.Features.GetWalletById;

public sealed class GetWalletByIdEndpoint : IMinimalEndpoint
{
    public IEndpointRouteBuilder MapEndpoint(IEndpointRouteBuilder builder)
    {
        builder.MapGet("/api/wallets/{walletId:guid}", async (Guid walletId, IMessageBus bus, CancellationToken ct) =>
            {
                GetWalletByIdResponse? response = await bus.InvokeAsync<GetWalletByIdResponse?>(new GetWalletByIdQuery(walletId), ct);

                return response is null ? Results.NotFound() : Results.Ok(response);
            })
            .WithName("GetWalletById")
            .WithSummary("Get a wallet by ID")
            .Produces<GetWalletByIdResponse>()
            .Produces(StatusCodes.Status404NotFound);

        return builder;
    }
}