using BuildingBlocks.Authorization;
using BuildingBlocks.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Wallet.Wallet.Features.TestingAuthorization;

// [Storage(typeof(WalletContext))]
public sealed class TestAuthorizationEndpoints : IMinimalEndpoint
{
    public IEndpointRouteBuilder MapEndpoint(IEndpointRouteBuilder builder)
    {
        RouteGroupBuilder group = builder.MapGroup("/test/auth").WithTags("Test Authorization");

        group.MapGet("/public", () => Results.Ok(new { message = "No auth required" }))
            .AllowAnonymous();

        group.MapGet("/whoami", (HttpContext ctx) => Results.Ok(new
            {
                isAuthenticated = ctx.User.Identity?.IsAuthenticated ?? false,
                claims = ctx.User.Claims.Select(c => new { c.Type, c.Value })
            }))
            .RequireAuthorization(AppPolicies.Authenticated);

        group.MapGet("/customer", () => Results.Ok(new { message = "Active customer" }))
            .RequireAuthorization(AppPolicies.ActiveCustomerOnly);

        group.MapGet("/p2p", () => Results.Ok(new { message = "Can perform P2P" }))
            .RequireAuthorization(AppPolicies.CanPerformP2P);

        group.MapGet("/bank-transfer", () => Results.Ok(new { message = "Can perform bank transfer" }))
            .RequireAuthorization(AppPolicies.CanPerformBankTransfer);

        group.MapGet("/agent-cash-in", () => Results.Ok(new { message = "Can perform agent cash-in" }))
            .RequireAuthorization(AppPolicies.CanAgentCashIn);

        group.MapGet("/merchant-settle", () => Results.Ok(new { message = "Can settle merchant funds" }))
            .RequireAuthorization(AppPolicies.CanSettleMerchantFunds);

        group.MapGet("/customer-data", () => Results.Ok(new { message = "Can view customer data" }))
            .RequireAuthorization(AppPolicies.CanViewCustomerData);

        group.MapGet("/wallet-lifecycle", () => Results.Ok(new { message = "Can manage wallet lifecycle" }))
            .RequireAuthorization(AppPolicies.CanManageWalletLifecycle);

        return builder;
    }
}