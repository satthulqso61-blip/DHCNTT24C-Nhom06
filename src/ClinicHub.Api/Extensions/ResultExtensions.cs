using System.Diagnostics;
using ClinicHub.Domain.Common;
using Microsoft.AspNetCore.Mvc;

namespace ClinicHub.Api.Extensions;

internal static class ResultExtensions
{
    public static IActionResult ToActionResult<T>(this Result<T> result, HttpContext httpContext)
    {
        if (result.IsSuccess)
        {
            return new OkObjectResult(result.Value);
        }

        return ToProblemResult(result.Error, httpContext);
    }

    public static IActionResult ToCreatedResult<T>(
        this Result<T> result,
        HttpContext httpContext,
        string? location = null)
    {
        if (result.IsSuccess)
        {
            return location is null
                ? new ObjectResult(result.Value) { StatusCode = StatusCodes.Status201Created }
                : new CreatedResult(location, result.Value);
        }

        return ToProblemResult(result.Error, httpContext);
    }

    public static IActionResult ToActionResult(this Result result, HttpContext httpContext)
    {
        if (result.IsSuccess)
        {
            return new NoContentResult();
        }

        return ToProblemResult(result.Error, httpContext);
    }

    private static ObjectResult ToProblemResult(Error error, HttpContext httpContext)
    {
        (int statusCode, string title) = error.Type switch
        {
            ErrorType.Validation => (StatusCodes.Status400BadRequest, "Validation failed"),
            ErrorType.Unauthorized => (StatusCodes.Status401Unauthorized, "Unauthorized"),
            ErrorType.Forbidden => (StatusCodes.Status403Forbidden, "Forbidden"),
            ErrorType.NotFound => (StatusCodes.Status404NotFound, "Resource not found"),
            ErrorType.Conflict => (StatusCodes.Status409Conflict, "Conflict"),
            _ => (StatusCodes.Status500InternalServerError, "Internal server error")
        };

        var problem = new ProblemDetails
        {
            Type = $"https://clinichub.local/errors/{error.Code}",
            Title = title,
            Status = statusCode,
            Detail = error.Message,
            Instance = httpContext.Request.Path
        };

        problem.Extensions["code"] = error.Code;
        problem.Extensions["traceId"] = Activity.Current?.Id ?? httpContext.TraceIdentifier;

        if (error.Extensions is not null)
        {
            foreach ((string key, object? value) in error.Extensions)
            {
                problem.Extensions[key] = value;
            }
        }

        return new ObjectResult(problem)
        {
            StatusCode = statusCode
        };
    }
}
