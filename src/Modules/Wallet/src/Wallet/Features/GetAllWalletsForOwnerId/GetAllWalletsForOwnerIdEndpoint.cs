using BuildingBlocks.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Wallet.Wallet.Features.GetAllWallets;
using Wallet.Wallet.Features.Shared.Routes;
using Wolverine;

namespace Wallet.Wallet.Features.GetAllWalletsForOwnerId;

public sealed class GetAllWalletsForOwnerIdEndpoint : IMinimalEndpoint
{
    public IEndpointRouteBuilder MapEndpoint(IEndpointRouteBuilder builder)
    {
        WalletRouteGroup.Map(builder).MapGet("/owner/{ownerUserId:guid}", async (
                Guid ownerUserId,
                int? page,
                int? pageSize,
                IMessageBus bus,
                CancellationToken ct) =>
            {
                GetAllWalletsForOwnerIdQuery query = new(
                    OwnerUserId: ownerUserId, 
                    Page: page ?? 1,
                    PageSize: pageSize ?? 20);

                GetAllWalletsResponse response = await bus.InvokeAsync<GetAllWalletsResponse>(query, ct);

                return Results.Ok(response);
            })
            .WithName("GetAllWalletsForOwnerId")
            .WithSummary("Get all wallets belonging to a user")
            .Produces<GetAllWalletsResponse>();

        return builder;
    }
}