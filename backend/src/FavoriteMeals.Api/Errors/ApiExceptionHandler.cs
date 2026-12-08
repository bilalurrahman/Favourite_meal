using FavoriteMeals.Api.Contracts;
using FavoriteMeals.Api.MealDb;
using Microsoft.AspNetCore.Diagnostics;

namespace FavoriteMeals.Api.Errors;

/// <summary>
/// Turns unhandled exceptions into the <c>{ code, message }</c> error shape:
/// 502 <c>UPSTREAM_UNAVAILABLE</c> when TheMealDB fails, 500 <c>INTERNAL_ERROR</c> for anything else.
/// </summary>
public sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var aborted = httpContext.RequestAborted.IsCancellationRequested;
        if (aborted && exception is OperationCanceledException)
        {
            // The caller went away and the work stopped because of it. Nothing went wrong.
            return true;
        }

        var (status, error) = exception switch
        {
            MealDbUnavailableException => (
                StatusCodes.Status502BadGateway,
                new ErrorResponse(
                    ErrorCodes.UpstreamUnavailable,
                    "The meal service is unavailable right now. Please try again.")),
            _ => (
                StatusCodes.Status500InternalServerError,
                new ErrorResponse(
                    ErrorCodes.InternalError,
                    "Something went wrong. Please try again.")),
        };

        if (status == StatusCodes.Status502BadGateway)
        {
            logger.LogWarning(exception, "TheMealDB is unavailable.");
        }
        else
        {
            logger.LogError(exception, "Unhandled exception.");
        }

        if (aborted)
        {
            // The error is logged, but the caller went away, so there is nobody to answer.
            return true;
        }

        httpContext.Response.StatusCode = status;
        await httpContext.Response.WriteAsJsonAsync(error, cancellationToken);
        return true;
    }
}
