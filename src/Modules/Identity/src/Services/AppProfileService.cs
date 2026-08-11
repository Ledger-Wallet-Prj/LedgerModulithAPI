// src/Modules/Identity/src/Services/CustomProfileService.cs

using System.Security.Claims;
using BuildingBlocks.Authorization;
using Duende.IdentityServer.Extensions;
using Duende.IdentityServer.Models;
using Duende.IdentityServer.Services;
using Identity.Identity.Models;
using Microsoft.AspNetCore.Identity;

namespace Identity.Services;

public sealed class AppProfileService : IProfileService
{
    private readonly UserManager<User> _userManager;
    private readonly IUserClaimsPrincipalFactory<User> _claimsFactory;

    public AppProfileService(UserManager<User> userManager, IUserClaimsPrincipalFactory<User> claimsFactory)
    {
        _userManager = userManager;
        _claimsFactory = claimsFactory;
    }

    public async Task GetProfileDataAsync(ProfileDataRequestContext context, CancellationToken cancellationToken)
    {
        string sub = context.Subject.GetSubjectId();
        
        User? user = await _userManager.FindByIdAsync(sub);

        if (user is null)
        {
            context.IssuedClaims = [];
            return;
        }
        
        ClaimsPrincipal principal = await _claimsFactory.CreateAsync(user);
        List<Claim> claims = principal.Claims.ToList();

        // Add user roles explicitly as standard role claims
        IList<string> roles = await _userManager.GetRolesAsync(user);
        foreach (string role in roles)
        {
            claims.Add(new Claim(AppClaimTypes.Role, role));
        }

        claims.Add(new(AppClaimTypes.Sub, user.Id.ToString()));
        claims.Add(new(AppClaimTypes.Email, user.Email ?? string.Empty));
        claims.Add(new(AppClaimTypes.KycTier, ((int)user.KycTier).ToString()));
        claims.Add(new(AppClaimTypes.IsBlacklisted, user.IsBlacklisted ? "true" : "false"));
        claims.Add(new(AppClaimTypes.RiskScore, user.RiskScore.ToString()));
        
        if (!string.IsNullOrWhiteSpace(user.PhoneNumber))
            claims.Add(new Claim(AppClaimTypes.PhoneNumber, user.PhoneNumber));

        if (user.WalletId is { } walletId)
            claims.Add(new Claim(AppClaimTypes.WalletId, walletId.ToString()));

        claims.AddRange(context.Subject.FindAll(AppClaimTypes.DeviceId));
        claims.AddRange(context.Subject.FindAll(AppClaimTypes.IsTrustedDevice));
        claims.AddRange(context.Subject.FindAll(AppClaimTypes.Amr));
        
        // Filter and assign requested claims to the token
        context.IssuedClaims.AddRange(claims);
    }

    public async Task IsActiveAsync(IsActiveContext context, CancellationToken cancellationToken)
    {
        string sub = context.Subject.GetSubjectId();
        User? user = await _userManager.FindByIdAsync(sub);
        context.IsActive = user is not null && !user.IsBlacklisted;
    }
}