namespace Identity.Configurations;

public sealed class AuthOptions
{
    /// <summary>
    /// The issuer URI used when generating identity tokens.
    /// This value should match the public URL of the identity server.
    /// </summary>
    public string IssuerUri { get; set; } = string.Empty;
}