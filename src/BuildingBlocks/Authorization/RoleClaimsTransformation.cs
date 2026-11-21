using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;

namespace BuildingBlocks.Authorization;

public sealed class RoleClaimsTransformation : IClaimsTransformation
{
    public Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        const string realmAccessClaim = "realm_access";

        foreach (var identity in principal.Identities)
        {
            if (!identity.IsAuthenticated) continue;

            string? realmAccess = identity.FindFirst(realmAccessClaim)?.Value;

            if (string.IsNullOrWhiteSpace(realmAccess)) continue;

            using JsonDocument document = JsonDocument.Parse(realmAccess);

            if (!document.RootElement.TryGetProperty("roles", out JsonElement roles))
                continue;

            foreach (JsonElement role in roles.EnumerateArray())
            {
                string? roleName = role.GetString();

                if (string.IsNullOrWhiteSpace(roleName)) continue;

                if (!identity.HasClaim(AppClaimTypes.Role, roleName))
                    identity.AddClaim(new Claim(AppClaimTypes.Role, roleName));
            }
        }

        return Task.FromResult(principal);
    }
}