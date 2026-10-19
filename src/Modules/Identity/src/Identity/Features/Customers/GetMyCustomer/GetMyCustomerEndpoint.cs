using System.Security.Claims;
using BuildingBlocks.Authorization;
using BuildingBlocks.Core.Result;
using BuildingBlocks.Web;
using Identity.Identity.Features.Customers.GetCustomerById;
using Identity.Identity.Features.Shared.Routes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Wolverine;

namespace Identity.Identity.Features.Customers.GetMyCustomer;

public sealed class GetMyCustomerEndpoint : IMinimalEndpoint
{
    public IEndpointRouteBuilder MapEndpoint(IEndpointRouteBuilder builder)
    {
        IdentityRouteGroup.Map(builder).MapGet("/customers/me",
                async (ClaimsPrincipal user, IMessageBus bus, CancellationToken ct) =>
                {
                    string? sub = user.FindFirstValue(AppClaimTypes.Sub);
                    if (string.IsNullOrEmpty(sub)) return Results.Unauthorized();

                    Result<GetCustomerByIdResponse> result =
                        await bus.InvokeAsync<Result<GetCustomerByIdResponse>>(new GetMyCustomerQuery(sub), ct);

                    return result.Match(
                        onSuccess: Results.Ok,
                        onFailure: ErrorHttpExtensions.ToProblem);
                })
            .RequireAuthorization(AppPolicies.Authenticated)
            .WithName("GetMyCustomer")
            .WithSummary("Get the customer profile of the authenticated user")
            .Produces<GetCustomerByIdResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return builder;
    }
}