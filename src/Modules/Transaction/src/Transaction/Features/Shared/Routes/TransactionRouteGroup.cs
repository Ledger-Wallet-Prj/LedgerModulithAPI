using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Transaction.Transaction.Features.Shared.Routes;

internal static class TransactionRouteGroup
{
    internal static RouteGroupBuilder Map(IEndpointRouteBuilder builder) =>
        builder.MapGroup("/api/transactions").WithTags("Transactions");
}