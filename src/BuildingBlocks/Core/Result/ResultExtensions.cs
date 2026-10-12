namespace BuildingBlocks.Core.Result;

public static class ResultExtensions
{
    /// <summary>
    /// Executes one of two functions depending on whether the result succeeded or failed.
    /// </summary>
    /// <typeparam name="TOut">The type returned by both functions.</typeparam>
    /// <param name="result">The result to inspect.</param>
    /// <param name="onSuccess">Invoked when the result is a success.</param>
    /// <param name="onFailure">Invoked with the error when the result is a failure.</param>
    /// <returns>The value returned by whichever function was invoked.</returns>
    public static TOut Match<TOut>(this Result result,
        Func<TOut> onSuccess,
        Func<Error, TOut> onFailure) =>
        result.IsSuccess ? onSuccess() : onFailure(result.Error);


    /// <summary>
    /// Executes one of two functions depending on whether the result succeeded or failed.
    /// </summary>
    /// <typeparam name="TValue">The type of the value carried by the result.</typeparam>
    /// <typeparam name="TOut">The type returned by both functions.</typeparam>
    /// <param name="result">The result to inspect.</param>
    /// <param name="onSuccess">Invoked with the value when the result is a success.</param>
    /// <param name="onFailure">Invoked with the error when the result is a failure.</param>
    /// <returns>The value returned by whichever function was invoked.</returns>
    public static TOut Match<TValue, TOut>(this Result<TValue> result,
        Func<TValue, TOut> onSuccess,
        Func<Error, TOut> onFailure) =>
        result.IsSuccess ? onSuccess(result.Value) : onFailure(result.Error);
}