using System.Security.Claims;
using BuildingBlocks.Authorization;
using BuildingBlocks.Core.Result;
using BuildingBlocks.Web;
using Identity.Identity.Features.Shared.Routes;
using Identity.Identity.Models;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Wolverine;

namespace Identity.Identity.Features.Merchants.GetMyMerchant;

public sealed record GetMyMerchantQuery(string KeycloakSubject);

public sealed record GetMyMerchantResponse(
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

public sealed class GetMyMerchantEndpoint : IMinimalEndpoint
{
    public IEndpointRouteBuilder MapEndpoint(IEndpointRouteBuilder builder)
    {
        IdentityRouteGroup.Map(builder).MapGet("/merchants/me", async (
                ClaimsPrincipal user,
                IMessageBus bus,
                CancellationToken ct) =>
            {
                string? subject = user.FindFirstValue(AppClaimTypes.Sub);

                if (string.IsNullOrWhiteSpace(subject)) 
                    return Results.Unauthorized();

                Result<GetMyMerchantResponse> result =
                    await bus.InvokeAsync<Result<GetMyMerchantResponse>>(new GetMyMerchantQuery(subject), ct);

                return result.Match(
                    onSuccess: Results.Ok,
                    onFailure: ErrorHttpExtensions.ToProblem);
            })
            .RequireAuthorization(AppPolicies.Authenticated)
            .WithName("GetMyMerchant")
            .WithSummary("Get the merchant profile of the authenticated user")
            .Produces<GetMyMerchantResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return builder;
    }
}