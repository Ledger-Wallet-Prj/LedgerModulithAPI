using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingBlocks.Authorization;

public static class AuthorizationExtensions
{
    public static IServiceCollection AddAuthorizationPolicies(this IServiceCollection services)
    {
        services.AddAuthorization(options =>
        {
            // General authentication
            options.AddPolicy(AppPolicies.Authenticated, policy => policy
                .RequireAuthenticatedUser());
            
            // ---------------- Customer Policies ----------------
            
            // options.AddPolicy(AppPolicies.ActiveUserOnly, policy => policy
            //     .RequireRole(AppRoles.Customer, AppRoles.Agent, AppRoles.Merchant)
            //     .RequireNotBlacklisted());
            //
            // options.AddPolicy(AppPolicies.CanPerformP2P, policy => policy
            //     .RequireActiveCustomer());
            //
            // options.AddPolicy(AppPolicies.CanPerformBankTransfer, policy => policy
            //     .RequireActiveCustomer()
            //     .RequireTrustedDevice());
            
            // ---------------- Agent & Merchant Policies ----------------

            // options.AddPolicy(AppPolicies.CanAgentCashIn, policy => policy
            //     .RequireRole(AppRoles.Agent)
            //     .RequireKycTier(KycTier.Full)
            //     .RequireNotBlacklisted());
            //
            // options.AddPolicy(AppPolicies.CanSettleMerchantFunds, policy => policy
            //     .RequireRole(AppRoles.Merchant)
            //     .RequireKycTier(KycTier.Full));
 
            // ---------------- Internal Compliance ----------------
 
            options.AddPolicy(AppPolicies.CanViewCustomerData, policy => policy
                .RequireRole(
                    AppRoles.SupportAgent,
                    AppRoles.RiskOfficer,
                    AppRoles.SystemAdmin,
                    AppRoles.KycChecker));
 
            options.AddPolicy(AppPolicies.CanManageWalletLifecycle, policy => policy
                .RequireRole(AppRoles.RiskOfficer, AppRoles.SystemAdmin)
                .RequireMfa());
        });
        
        services.AddTransient<IClaimsTransformation, RoleClaimsTransformation>();
        
        return services;
    }
}