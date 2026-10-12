using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Wallet.Wallet.Features.Shared.Routes;

internal static class WalletRouteGroup
{
    internal static RouteGroupBuilder Map(IEndpointRouteBuilder builder) =>
        builder.MapGroup("/api/wallets").WithTags("Wallets");
}