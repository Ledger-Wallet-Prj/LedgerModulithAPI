using System.Collections.Immutable;
using System.Security.Claims;
using BuildingBlocks.Authorization;
using BuildingBlocks.Web;
using Identity.Data;
using Identity.Identity.Models;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;

namespace Identity.Identity.Features.TokenEndpoint;

public sealed class TokenEndpoint : IMinimalEndpoint
{
    public IEndpointRouteBuilder MapEndpoint(IEndpointRouteBuilder builder)
    {
        builder.MapPost("/connect/token", HandleAsync);
        return builder;
    }

    public static async Task<IResult> HandleAsync(
        HttpContext httpContext,
        UserManager<User> userManager,
        SignInManager<User> signInManager,
        IdentityContext dbContext)
    {
        OpenIddictRequest request = httpContext.GetOpenIddictServerRequest()
            ?? throw new InvalidOperationException("The OpenIddict request cannot be retrieved.");

        if (!request.IsPasswordGrantType())
            throw new NotImplementedException("Only the password grant is implemented.");

        User? user = await userManager.FindByNameAsync(request.Username!)
                     ?? await userManager.FindByEmailAsync(request.Username!);

        if (user is null || user.IsBlacklisted)
            return Forbid("Invalid username or password, or account is blacklisted.");

        SignInResult signInResult =
            await signInManager.CheckPasswordSignInAsync(user, request.Password!, lockoutOnFailure: true);
        if (!signInResult.Succeeded)
            return Forbid("Invalid username or password.");

        ClaimsIdentity identity = new(
            authenticationType: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme,
            nameType: OpenIddictConstants.Claims.Name,
            roleType: OpenIddictConstants.Claims.Role);

        identity.SetClaim(OpenIddictConstants.Claims.Subject, user.Id.ToString());
        identity.SetClaim(OpenIddictConstants.Claims.Email, user.Email);
        identity.SetClaim(AppClaimTypes.KycTier, ((int)user.KycTier).ToString());
        identity.SetClaim(AppClaimTypes.IsBlacklisted, "false"); // already filtered above
        identity.SetClaim(AppClaimTypes.RiskScore, user.RiskScore.ToString());
        if (user.WalletId is { } walletId)
            identity.SetClaim(AppClaimTypes.WalletId, walletId.ToString());

        foreach (string role in await userManager.GetRolesAsync(user))
            identity.AddClaim(new Claim(OpenIddictConstants.Claims.Role, role));

        // ---------------- AMR + device trust ----------------
        string? mpin = httpContext.Request.Form["mpin"];
        string? otp = httpContext.Request.Form["otp"];
        string? deviceId = httpContext.Request.Form["device_id"];

        List<string> amr = [AmrMethods.ToClaimValue(AmrMethod.Password)];
        if (!string.IsNullOrEmpty(mpin)) amr.Add(AmrMethods.ToClaimValue(AmrMethod.Mpin));
        if (!string.IsNullOrEmpty(otp)) amr.Add(AmrMethods.ToClaimValue(AmrMethod.Otp));
        if (mpin is not null || otp is not null) amr.Add(AmrMethods.ToClaimValue(AmrMethod.Mfa));
        foreach (string a in amr)
            identity.AddClaim(new Claim(AppClaimTypes.Amr, a));

        bool isTrustedDevice = false;

        if (!string.IsNullOrEmpty(deviceId))
        {
            UserDevice? device = await dbContext.UserDevices
                .FirstOrDefaultAsync(d => d.UserId == user.Id && d.DeviceId == deviceId);

            if (device is null)
            {
                dbContext.UserDevices.Add(new UserDevice
                {
                    Id = Guid.NewGuid(),
                    UserId = user.Id,
                    DeviceId = deviceId,
                    IsTrusted = false
                });
                await dbContext.SaveChangesAsync();
                // isTrustedDevice stays false — brand-new devices start untrusted,
                // same rule the old ResourceOwnerPasswordValidator enforced.
            }
            else
            {
                isTrustedDevice = device.IsTrusted;
            }

            identity.AddClaim(new Claim(AppClaimTypes.DeviceId, deviceId));
        }

        identity.AddClaim(new Claim(AppClaimTypes.IsTrustedDevice, isTrustedDevice ? "true" : "false"));

        // ---------------- Scopes ----------------
        ImmutableArray<string> scopes = request.GetScopes();
        identity.SetScopes(scopes);
        
        List<string> audiences = [];
        
        if (scopes.Contains("wallet_api")) audiences.Add("wallet_api");
        if (scopes.Contains("identity_api")) audiences.Add("identity_api");
        if (scopes.Contains("ledger_modular_monolith")) audiences.Add("ledger_modular_monolith");
        
        identity.SetAudiences(audiences);
        
        identity.SetDestinations(claim => [OpenIddictConstants.Destinations.AccessToken]);

        return Results.SignIn(new ClaimsPrincipal(identity),
            authenticationScheme: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);

        IResult Forbid(string description) => Results.Forbid(
            authenticationSchemes: [OpenIddictServerAspNetCoreDefaults.AuthenticationScheme],
            properties: new AuthenticationProperties(new Dictionary<string, string?>
            {
                [OpenIddictServerAspNetCoreConstants.Properties.Error] = OpenIddictConstants.Errors.InvalidGrant,
                [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = description
            }));
    }
}