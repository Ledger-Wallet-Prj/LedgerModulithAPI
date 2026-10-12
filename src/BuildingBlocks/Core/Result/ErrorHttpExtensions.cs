using Microsoft.AspNetCore.Http;

namespace BuildingBlocks.Core.Result;

/// <summary>
/// HTTP-specific extensions for <see cref="Error"/>.
/// </summary>
public static class ErrorHttpExtensions
{
    public static IResult ToProblem(this Error error) =>
        Results.Problem(
            statusCode: error.Type switch
            {
                ErrorType.Validation => StatusCodes.Status400BadRequest,
                ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
                ErrorType.Forbidden => StatusCodes.Status403Forbidden,
                ErrorType.NotFound => StatusCodes.Status404NotFound,
                ErrorType.Conflict => StatusCodes.Status409Conflict,
                ErrorType.Failure => StatusCodes.Status422UnprocessableEntity,
                _ => StatusCodes.Status500InternalServerError // Unexpected
            },
            title: error.Code,
            detail: error.Description
        );
}