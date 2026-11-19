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

namespace Identity.Identity.Features.Customers.GetMyCustomer;

public sealed record GetMyCustomerQuery(string KeycloakSubject);

public sealed record GetMyCustomerResponse(
    Guid CustomerId,
    string FirstName,
    string LastName,
    string Email,
    bool EmailVerified,
    string PhoneNumber,
    bool PhoneNumberConfirmed,
    UserAddress? Address,
    CustomerStatus Status,
    decimal RewardPoints,
    DateTimeOffset CreatedAt);

public sealed class GetMyCustomerEndpoint : IMinimalEndpoint
{
    public IEndpointRouteBuilder MapEndpoint(IEndpointRouteBuilder builder)
    {
        IdentityRouteGroup.Map(builder).MapGet("/customers/me", async (
                ClaimsPrincipal user,
                IMessageBus bus,
                CancellationToken ct) =>
            {
                string? subject = user.FindFirstValue(AppClaimTypes.Sub);

                if (string.IsNullOrWhiteSpace(subject))
                    return Results.Unauthorized();

                Result<GetMyCustomerResponse> result = await bus.InvokeAsync<Result<GetMyCustomerResponse>>(
                    new GetMyCustomerQuery(subject), ct);

                return result.Match(
                    onSuccess: Results.Ok,
                    onFailure: ErrorHttpExtensions.ToProblem);
            })
            .RequireAuthorization(AppPolicies.Authenticated)
            .WithName("GetMyCustomer")
            .WithSummary("Get the customer profile of the authenticated user")
            .Produces<GetMyCustomerResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return builder;
    }
}