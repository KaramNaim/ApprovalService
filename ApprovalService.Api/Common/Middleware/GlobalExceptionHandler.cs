using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using ApprovalService.Domain.Common;

namespace ApprovalService.Api.Common.Middleware;

public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var traceId = httpContext.TraceIdentifier;

        switch (exception)
        {
            case ValidationException validationException:
                logger.LogWarning(exception, "Validation failed | TraceId: {TraceId}", traceId);
                var errors = string.Join(" | ", validationException.Errors.Select(e => e.ErrorMessage));
                httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
                await httpContext.Response.WriteAsJsonAsync(
                    ResponseModel<object>.IsError($"Validation failed: {errors}"), cancellationToken);
                break;

            case KeyNotFoundException:
                logger.LogWarning(exception, "Resource not found | TraceId: {TraceId}", traceId);
                httpContext.Response.StatusCode = StatusCodes.Status404NotFound;
                await httpContext.Response.WriteAsJsonAsync(
                    ResponseModel<object>.IsError("The requested resource was not found."), cancellationToken);
                break;

            case UnauthorizedAccessException:
                logger.LogWarning(exception, "Unauthorized access | TraceId: {TraceId}", traceId);
                httpContext.Response.StatusCode = StatusCodes.Status403Forbidden;
                await httpContext.Response.WriteAsJsonAsync(
                    ResponseModel<object>.IsError("You do not have permission to perform this action."), cancellationToken);
                break;

            case OperationCanceledException:
                logger.LogInformation("Request cancelled | TraceId: {TraceId}", traceId);
                httpContext.Response.StatusCode = 499; // Client Closed Request
                await httpContext.Response.WriteAsJsonAsync(
                    ResponseModel<object>.IsError("Request was cancelled."), cancellationToken);
                break;

            default:
                logger.LogError(exception, "Unhandled exception | TraceId: {TraceId}", traceId);
                httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
                await httpContext.Response.WriteAsJsonAsync(
                    ResponseModel<object>.IsError("An unexpected error occurred. Use TraceId for support."), cancellationToken);
                break;
        }

        return true;
    }
}
