using BuildingBlocks.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Wallet.Wallet.Features.Shared.Routes;
using Wallet.Wallet.Models.Write;
using Wolverine;

namespace Wallet.Wallet.Features.GetAllWallets;

public sealed class GetAllWalletsEndpoint : IMinimalEndpoint
{
    public IEndpointRouteBuilder MapEndpoint(IEndpointRouteBuilder builder)
    {
        WalletRouteGroup.Map(builder).MapGet("/", async (
                int? page,
                int? pageSize,
                Guid? ownerUserId,
                Guid? ownerMerchantId,
                WalletStatus? status,
                IMessageBus bus,
                CancellationToken ct) =>
            {
                GetAllWalletsQuery query = new(
                    Page: page ?? 1,
                    PageSize: pageSize ?? 20,
                    OwnerUserId: ownerUserId,
                    OwnerMerchantId: ownerMerchantId,
                    Status: status);

                GetAllWalletsResponse response = await bus.InvokeAsync<GetAllWalletsResponse>(query, ct);

                return Results.Ok(response);
            })
            .WithName("GetAllWallets")
            .WithSummary("Get wallets with pagination and optional filters")
            .Produces<GetAllWalletsResponse>();

        return builder;
    }
}