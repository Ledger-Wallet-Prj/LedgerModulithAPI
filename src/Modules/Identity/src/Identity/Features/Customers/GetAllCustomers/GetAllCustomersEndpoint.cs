using BuildingBlocks.Web;
using Identity.Identity.Features.Shared.Routes;
using Identity.Identity.Models;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Wolverine;

namespace Identity.Identity.Features.Customers.GetAllCustomers;

public sealed class GetAllCustomersEndpoint : IMinimalEndpoint
{
    public IEndpointRouteBuilder MapEndpoint(IEndpointRouteBuilder builder)
    {
        IdentityRouteGroup.Map(builder).MapGet("/customers", async (
                int? page,
                int? pageSize,
                string? address,
                CustomerStatus? status,
                IMessageBus bus,
                CancellationToken ct) =>
            {
                GetAllCustomersQuery query = new(
                    Page: page ?? 1,
                    PageSize: pageSize ?? 20,
                    Address: address,
                    Status: status);

                GetAllCustomersResponse response = await bus.InvokeAsync<GetAllCustomersResponse>(query, ct);

                return Results.Ok(response);
            })
            .WithName("GetAllCustomers")
            .WithSummary("Get customers with pagination and optional filters")
            .Produces<GetAllCustomersResponse>();

        return builder;
    }
}