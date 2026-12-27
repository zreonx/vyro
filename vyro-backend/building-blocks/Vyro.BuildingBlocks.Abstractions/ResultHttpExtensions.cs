using Microsoft.AspNetCore.Http;
using Vyro.BuildingBlocks.Abstractions;

namespace Vyro.BuildingBlocks.Abstractions;

public static class ResultHttpExtensions
{
    public static IResult ToProblemHttpResult(this Error error, string? traceId = null)
    {
        var status = error.Type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status500InternalServerError
        };

        return Results.Problem(
            title: error.Code,
            detail: error.Message,
            statusCode: status,
            extensions: traceId is not null
                ? new Dictionary<string, object?> { ["correlationId"] = traceId }
                : null);
    }
}
