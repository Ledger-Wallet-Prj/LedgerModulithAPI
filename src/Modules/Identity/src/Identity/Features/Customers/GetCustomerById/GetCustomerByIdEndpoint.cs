using BuildingBlocks.Core.Result;
using BuildingBlocks.Web;
using Identity.Identity.Features.Shared.Routes;
using Identity.Identity.Models;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Wolverine;

namespace Identity.Identity.Features.Customers.GetCustomerById;

public sealed record GetCustomerByIdQuery(Guid CustomerId);

public sealed record GetCustomerByIdResponse(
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

public sealed class GetCustomerByIdEndpoint : IMinimalEndpoint
{
    public IEndpointRouteBuilder MapEndpoint(IEndpointRouteBuilder builder)
    {
        IdentityRouteGroup.Map(builder).MapGet("/customers/{customerId:guid}", async (
                Guid customerId,
                IMessageBus bus,
                CancellationToken ct) =>
            {
                Result<GetCustomerByIdResponse> result = await bus.InvokeAsync<Result<GetCustomerByIdResponse>>(
                    new GetCustomerByIdQuery(customerId), ct);

                return result.Match(
                    onSuccess: Results.Ok,
                    onFailure: ErrorHttpExtensions.ToProblem);
            })
            .WithName("GetCustomerById")
            .WithSummary("Get a customer by ID")
            .Produces<GetCustomerByIdResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return builder;
    }
}