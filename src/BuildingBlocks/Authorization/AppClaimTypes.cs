namespace BuildingBlocks.Authorization;

public static class AppClaimTypes
{
    // ---------- Identity & State Claims ----------
    /// <summary>Unique User ID, e.g. usr_88391203. Standard "sub" claim.</summary>
    public const string Sub = "sub";

    /// <summary>Primary user identifier, e.g. +9779801234567.</summary>
    public const string PhoneNumber = "phone_number";

    /// <summary>User email address.</summary>
    public const string Email = "email";
    
    public const string Role = "role";

    /// <summary>Associated primary wallet stream GUID.</summary>
    public const string WalletId = "wallet_id";

    // ---------- Risk & Identity Verification Claims ----------

    /// <summary>Identity verification level. See <see cref="KycTier"/>.</summary>
    public const string KycTier = "kyc_tier";

    /// <summary>"true" / "false" - whether the user is globally banned.</summary>
    public const string IsBlacklisted = "is_blacklisted";

    /// <summary>Dynamic risk score calculated at login. See <see cref="RiskScoreLevel"/>.</summary>
    public const string RiskScore = "risk_score";

    // ---------- Device & Session Claims ----------

    /// <summary>Unique hardware fingerprint of the current device, e.g. dev_99a812b.</summary>
    public const string DeviceId = "device_id";

    /// <summary>"true" / "false" - whether the current device is bound to the account.</summary>
    public const string IsTrustedDevice = "is_trusted_device";

    /// <summary>
    /// Authentication Method Reference. Emitted as one claim per method
    /// (e.g. two "amr" claims: "pwd" and "mfa") so RequireClaim(Amr, "mfa")
    /// matches regardless of what else is present.
    /// </summary>
    public const string Amr = "amr";
}


/// <summary>kyc_tier claim values.</summary>
public enum KycTier
{
    /// <summary>Phone/Email only.</summary>
    Unverified,

    /// <summary>Citizenship/ID + Address submitted.</summary>
    Full
}

/// <summary>Individual values that can appear in the "amr" claim.</summary>
public enum AmrMethod
{
    /// <summary>Password / biometric login only.</summary>
    Password,

    /// <summary>MPIN verified.</summary>
    Mpin,

    /// <summary>SMS OTP verified.</summary>
    Otp,

    /// <summary>Hardware / TOTP 2FA verified.</summary>
    Mfa
}

/// <summary>risk_score claim values.</summary>
public enum RiskScoreLevel
{
    Low,
    Medium,
    High
}