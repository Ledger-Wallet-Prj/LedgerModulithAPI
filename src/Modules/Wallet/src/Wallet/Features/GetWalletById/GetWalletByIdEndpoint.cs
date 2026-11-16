using BuildingBlocks.Core.Result;
using BuildingBlocks.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Wallet.Wallet.Features.Shared.Routes;
using Wallet.Wallet.Models.Read;
using Wallet.Wallet.Models.Write;
using Wolverine;

namespace Wallet.Wallet.Features.GetWalletById;

public sealed record GetWalletByIdRequest(Guid WalletId);

public sealed record GetWalletByIdResponse(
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
    public static GetWalletByIdResponse From(WalletReadModel wallet)
    {
        return new GetWalletByIdResponse(
            Id: wallet.Id,
            OwnerUserId: wallet.OwnerUserId,
            OwnerMerchantId: wallet.OwnerMerchantId,
            Type: wallet.Type,
            Currency: wallet.Currency,
            Name: wallet.Name,
            Status: wallet.Status,
            IsDefault: wallet.IsDefault,
            KycLevel: wallet.KycLevel,
            Balance: wallet.Balance,
            OpenedAt: wallet.OpenedAt);
    }
}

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
                        await bus.InvokeAsync<Result<GetWalletByIdResponse>>(new GetWalletByIdRequest(walletId), ct);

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