using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Identity.Identity.Features.Shared.Routes;

internal static class IdentityRouteGroup
{
    internal static RouteGroupBuilder Map(IEndpointRouteBuilder builder) =>
        builder.MapGroup("/api/identity").WithTags("Identity");
}