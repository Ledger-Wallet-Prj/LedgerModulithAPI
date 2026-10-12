namespace BuildingBlocks.Core.Result;

/// <summary>
/// Represent application errors.
/// </summary>
/// <param name="Code">Unique name for the error in the application, e.g. "Wallet.NotFound".</param>
/// <param name="Description">Developer-friendly details about the error</param>
/// <param name="Type">The category of the error, used to pick an HTTP status.</param>
public sealed record Error(string Code, string Description, ErrorType Type =  ErrorType.Failure)
{
    /// <summary>
    /// Sentinel value used by successful results to indicate the absence of an error.
    /// </summary>
    public static readonly Error None = new(string.Empty, string.Empty);

    /// <summary>
    /// Error produced when a <c>null</c> value is implicitly converted into a result.
    /// </summary>
    public static readonly Error NullValue = new("Error.NullValue", "A null value was provided.");
}

/// <summary>
/// Categorizes an <see cref="Error"/>.
/// </summary>
public enum ErrorType
{
    Failure,
    Unexpected,
    Validation,
    Conflict,
    NotFound,
    Unauthorized,
    Forbidden,
}