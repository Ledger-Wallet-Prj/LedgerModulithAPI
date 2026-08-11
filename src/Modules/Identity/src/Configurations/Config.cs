using BuildingBlocks.Authorization;
using Duende.IdentityServer;
using Duende.IdentityServer.Models;
using Identity.Identity.Constants;

namespace Identity.Configurations;

public static class Config
{
    /// <summary>
    /// Identity resources that can be requested by clients.
    /// </summary>
    public static IReadOnlyList<IdentityResource> IdentityResources =>
    [
        new IdentityResources.OpenId(),
        new IdentityResources.Profile(),
        new IdentityResources.Email(),

        // Custom identity resource exposing user roles.
        new IdentityResource(
            name: Constants.StandardScopes.Roles,
            displayName: "User roles",
            userClaims: [ AppClaimTypes.Role ])
    ];

    /// <summary>
    /// API scopes available to client applications.
    /// </summary>
    public static IReadOnlyList<ApiScope> ApiScopes =>
    [
        new(Constants.StandardScopes.LedgerModularMonolith),
        new(Constants.StandardScopes.IdentityApi),
        new(Constants.StandardScopes.WalletApi)
    ];


    /// <summary>
    /// API resources protected by IdentityServer.
    /// </summary>
    public static IReadOnlyList<ApiResource> ApiResources =>
    [
        new(Constants.StandardScopes.LedgerModularMonolith)
        {
            Scopes = { Constants.StandardScopes.LedgerModularMonolith },
            UserClaims = { AppClaimTypes.Role, "name" }
        },
        new(Constants.StandardScopes.IdentityApi)
        {
            Scopes = { Constants.StandardScopes.IdentityApi },
            UserClaims = { AppClaimTypes.Role, "name" }
        },
        new(Constants.StandardScopes.WalletApi)
        {
            Scopes = { Constants.StandardScopes.WalletApi },
            UserClaims = { AppClaimTypes.Role, "name" }
        }
    ];

    /// <summary>
    /// Client applications allowed to request tokens.
    /// </summary>
    public static IReadOnlyList<Client> Clients =>
    [
        new()
        {
            ClientId = "ledger_api_client",
            ClientName = "Ledger API Client",

            // Uses Resource Owner Password Credentials grant.
            AllowedGrantTypes = GrantTypes.ResourceOwnerPassword,

            ClientSecrets = { new Secret("secret".Sha256()) },

            AllowedScopes =
            {
                IdentityServerConstants.StandardScopes.OpenId,
                IdentityServerConstants.StandardScopes.Profile,
                Constants.StandardScopes.Roles,
                Constants.StandardScopes.IdentityApi,
                Constants.StandardScopes.WalletApi,
                Constants.StandardScopes.LedgerModularMonolith,
            },

            AccessTokenLifetime = 3600,
            IdentityTokenLifetime = 3600,

            // Include user claims directly in the ID token.
            AlwaysIncludeUserClaimsInIdToken = true
        }
    ];
}