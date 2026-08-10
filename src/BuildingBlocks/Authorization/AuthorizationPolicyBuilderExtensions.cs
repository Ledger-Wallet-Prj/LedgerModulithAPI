using Microsoft.AspNetCore.Authorization;

namespace BuildingBlocks.Authorization;

internal static class AuthorizationPolicyBuilderExtensions
{
    /// <summary>Requires the user to have a specific KYC level or higher.</summary>
    internal static AuthorizationPolicyBuilder RequireKycTier(this AuthorizationPolicyBuilder builder, KycTier tier)
        => builder.RequireClaim(AppClaimTypes.KycTier, ((int)tier).ToString());

    /// <summary>Ensures the account is not globally banned.</summary>
    internal static AuthorizationPolicyBuilder RequireNotBlacklisted(this AuthorizationPolicyBuilder builder)
        => builder.RequireClaim(AppClaimTypes.IsBlacklisted, "false");

    /// <summary>Requires the request to come from an authenticated bound device.</summary>
    internal static AuthorizationPolicyBuilder RequireTrustedDevice(this AuthorizationPolicyBuilder builder)
        => builder.RequireClaim(AppClaimTypes.IsTrustedDevice, "true");

    // ---------------- Composite Claims ----------------

    /// <summary>Composite Rule: Requires an active, non-blacklisted customer with required KYC.</summary>
    internal static AuthorizationPolicyBuilder RequireActiveCustomer(
        this AuthorizationPolicyBuilder builder,
        KycTier requiredKyc = KycTier.Full)
    {
        return builder
            .RequireRole(AppRoles.Customer)
            .RequireKycTier(requiredKyc)
            .RequireNotBlacklisted();
    }

    // ---------------- Authentication Method Reference Claims ----------------

    /// <summary>Requires a specific Authentication Method Reference in the session "amr" claim.</summary>
    internal static AuthorizationPolicyBuilder RequireAmr(this AuthorizationPolicyBuilder builder, AmrMethod method)
        => builder.RequireClaim(AppClaimTypes.Amr, ToAmrFormat(method));

    /// <summary>Requires Multi-Factor Authentication in the session amr claim.</summary>
    internal static AuthorizationPolicyBuilder RequireMfa(this AuthorizationPolicyBuilder builder)
        => builder.RequireAmr(AmrMethod.Mfa);

    /// <summary>Convert Amr Enums to string.</summary>
    private static string ToAmrFormat(AmrMethod method) => method switch
    {
        AmrMethod.Password => "pwd",
        AmrMethod.Mpin => "m_pin",
        AmrMethod.Otp => "otp",
        AmrMethod.Mfa => "mfa",
        _ => throw new ArgumentOutOfRangeException(nameof(method), method, null)
    };
}