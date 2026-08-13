namespace BuildingBlocks.Authorization;

public static class AmrMethods
{
    /// <summary>Convert Amr Enums to string.</summary>
    public static string ToClaimValue(AmrMethod method) => method switch
    {
        AmrMethod.Password => "pwd",
        AmrMethod.Mpin => "m_pin",
        AmrMethod.Otp => "otp",
        AmrMethod.Mfa => "mfa",
        _ => throw new ArgumentOutOfRangeException(nameof(method), method, null)
    };
}