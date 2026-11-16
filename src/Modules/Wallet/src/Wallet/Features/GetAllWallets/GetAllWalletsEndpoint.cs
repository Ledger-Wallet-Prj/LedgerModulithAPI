using BuildingBlocks.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Wallet.Wallet.Features.Shared.Routes;
using Wallet.Wallet.Models.Read;
using Wallet.Wallet.Models.Write;
using Wolverine;

namespace Wallet.Wallet.Features.GetAllWallets;


public sealed record GetAllWalletsRequest(
    int Page = 1,
    int PageSize = 20,
    Guid? OwnerUserId = null,
    Guid? OwnerMerchantId = null,
    WalletStatus? Status = null);


public sealed record GetAllWalletsResponse(IReadOnlyList<WalletListItem> Items, int Page, int PageSize, int TotalCount);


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
                GetAllWalletsRequest request = new(
                    Page: page ?? 1,
                    PageSize: pageSize ?? 20,
                    OwnerUserId: ownerUserId,
                    OwnerMerchantId: ownerMerchantId,
                    Status: status);

                GetAllWalletsResponse response = await bus.InvokeAsync<GetAllWalletsResponse>(request, ct);

                return Results.Ok(response);
            })
            .WithName("GetAllWallets")
            .WithSummary("Get wallets with pagination and optional filters")
            .Produces<GetAllWalletsResponse>();

        return builder;
    }
}


public sealed record WalletListItem(
    Guid Id,
    Guid OwnerUserId,
    Guid? OwnerMerchantId,
    WalletType Type,
    string Currency,
    string Name,
    WalletStatus Status,
    bool IsDefault,
    int KycLevel,
    long Balance,
    DateTimeOffset OpenedAt)
{
    public static WalletListItem From(WalletReadModel wallet) =>
        new(
            wallet.Id,
            wallet.OwnerUserId,
            wallet.OwnerMerchantId,
            wallet.Type,
            wallet.Currency,
            wallet.Name,
            wallet.Status,
            wallet.IsDefault,
            wallet.KycLevel,
            wallet.Balance,
            wallet.OpenedAt);
}