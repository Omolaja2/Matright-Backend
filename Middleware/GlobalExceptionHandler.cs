using Matright.Api.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Matright.Api.Middleware;

public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var status = StatusCodes.Status500InternalServerError;
        var problem = new ProblemDetails
        {
            Status = status,
            Title = "An unexpected error occurred.",
            Detail = "An unexpected error occurred."
        };

        switch (exception)
        {
            case ApiValidationException validation:
                status = StatusCodes.Status400BadRequest;
                problem.Status = status;
                problem.Title = "Validation failed.";
                problem.Extensions["errors"] = validation.Errors;
                break;
            case NotFoundException notFound:
                status = StatusCodes.Status404NotFound;
                problem.Status = status;
                problem.Title = notFound.Message;
                break;
            case ConflictException conflict:
                status = StatusCodes.Status409Conflict;
                problem.Status = status;
                problem.Title = conflict.Message;
                break;
            case BadHttpRequestException badRequest:
                status = StatusCodes.Status400BadRequest;
                problem.Status = status;
                problem.Title = "Invalid request body.";
                problem.Detail = badRequest.Message;
                break;
            case UnauthorizedAccessException:
                status = StatusCodes.Status401Unauthorized;
                problem.Status = status;
                problem.Title = "Authentication required.";
                break;
            default:
                logger.LogError(exception, "Unhandled exception");
                break;
        }

        httpContext.Response.StatusCode = status;
        await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
        return true;
    }
}
