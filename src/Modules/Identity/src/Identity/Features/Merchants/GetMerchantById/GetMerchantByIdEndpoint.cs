using BuildingBlocks.Core.Result;
using BuildingBlocks.Web;
using Identity.Identity.Features.Shared.Routes;
using Identity.Identity.Models;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Wolverine;

namespace Identity.Identity.Features.Merchants.GetMerchantById;

public sealed record GetMerchantByIdQuery(Guid MerchantId);

public sealed record GetMerchantByIdResponse(
    Guid MerchantId,
    string FirstName,
    string LastName,
    string Email,
    bool EmailVerified,
    string PhoneNumber,
    bool PhoneNumberConfirmed,
    UserAddress? Address,
    string CompanyName,
    string PanNumber,
    BusinessType BusinessType,
    MerchantStatus Status,
    DateTimeOffset CreatedAt);

public sealed class GetMerchantByIdEndpoint : IMinimalEndpoint
{
    public IEndpointRouteBuilder MapEndpoint(IEndpointRouteBuilder builder)
    {
        IdentityRouteGroup.Map(builder).MapGet("/merchants/{merchantId:guid}", async (
                Guid merchantId,
                IMessageBus bus,
                CancellationToken ct) =>
            {
                Result<GetMerchantByIdResponse> result =
                    await bus.InvokeAsync<Result<GetMerchantByIdResponse>>(new GetMerchantByIdQuery(merchantId), ct);

                return result.Match(
                    onSuccess: Results.Ok,
                    onFailure: ErrorHttpExtensions.ToProblem);
            })
            .WithName("GetMerchantById")
            .WithSummary("Get a merchant by ID")
            .Produces<GetMerchantByIdResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return builder;
    }
}