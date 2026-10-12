namespace BuildingBlocks.Core.Result;


/// <summary>
/// Represents the outcome of an operation that does not return a value.
/// An outcome is either a success, or a failure carrying an <see cref="Core.Result.Error"/>.
/// </summary>
public class Result
{
    protected Result(bool isSuccess, Error error)
    {
        if (isSuccess != (error == Error.None))
            throw new ArgumentException("Invalid error", nameof(error));

        IsSuccess = isSuccess;
        Error = error;
    }

    public bool IsSuccess { get; }

    public bool IsFailure => !IsSuccess;

    public Error Error { get; }

    /// <summary>
    /// Creates a successful result without a value.
    /// </summary>
    public static Result Success() => new(true, Error.None);

    /// <summary>
    /// Creates a failed result without a value.
    /// </summary>
    /// <param name="error">The error describing the failure.</param>
    public static Result Failure(Error error) => new(false, error);
    
    /// <summary>
    /// Creates a successful result carrying a value.
    /// </summary>
    /// <typeparam name="TValue">The type of the value.</typeparam>
    /// <param name="value">The value produced by the operation.</param>
    public static Result<TValue> Success<TValue>(TValue value) => new(value, isSuccess: true, Error.None);
    
    /// <summary>
    /// Creates a failed result for an operation that would otherwise return a value.
    /// </summary>
    /// <typeparam name="TValue">The type of the value the operation would have returned.</typeparam>
    /// <param name="error">The error describing the failure.</param>
    public static Result<TValue> Failure<TValue>(Error error) => new(default, isSuccess: false, error);
}


/// <summary>
/// Represents the outcome of an operation that returns a value on success,
/// or an <see cref="Core.Result.Error"/> on failure.
/// </summary>
/// <typeparam name="TValue">The type of the value returned on success.</typeparam>
public class Result<TValue> : Result
{
    protected internal Result(TValue? value, bool isSuccess, Error error) : base(isSuccess, error)
    {
        Value = value;
    }

    /// <summary>
    /// The value of a successful result.
    /// Accessing it on a failed result throws <see cref="InvalidOperationException"/>.
    /// </summary>
    public TValue Value => IsSuccess
        ? field!
        : throw new InvalidOperationException("The value of a failed result can't be accessed.");

    public static implicit operator Result<TValue>(TValue value) => Success(value);

    public static implicit operator Result<TValue>(Error error) => Failure<TValue>(error);
}