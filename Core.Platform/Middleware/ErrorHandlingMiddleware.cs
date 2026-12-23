using System.Data;
using System.Data.Common;
using System.Net;
using System.Text.Json;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// Turns unhandled exceptions into JSON errors. Business exceptions keep their (user-facing) message; database and
/// unexpected errors get a generic message so SQL, connection details or stack information never reach the client.
/// Every response carries a correlation id that matches the server log entry.
/// </summary>
public class ErrorHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ErrorHandlingMiddleware> _logger;
    public ErrorHandlingMiddleware(RequestDelegate next, ILogger<ErrorHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            var correlationId = context.TraceIdentifier;
            _logger.LogError(ex, "Unhandled exception caught by middleware. CorrelationId={CorrelationId}", correlationId);

            await HandleExceptionAsync(context, ex, correlationId);
        }
    }

    private static Task HandleExceptionAsync(HttpContext context, Exception exception, string correlationId)
    {
        HttpStatusCode statusCode;
        string message;
        switch (exception)
        {
            case DuplicateNameException duplicateEx:
                statusCode = HttpStatusCode.Conflict; // 409
                message = duplicateEx.Message ?? "Duplicate data error.";
                break;

            case ArgumentException argEx:
                statusCode = HttpStatusCode.BadRequest; // 400
                message = argEx.Message ?? "Invalid argument.";
                break;

            // No current authorization context (the Auth service is unreachable): deny, and say it is temporary.
            case BuildingBlocks.Authorization.Enforcement.AuthorizationUnavailableException:
                statusCode = HttpStatusCode.ServiceUnavailable; // 503
                message = "Authorization is temporarily unavailable. Please retry.";
                context.Response.Headers.RetryAfter = "5";
                break;

            // The auth service's user directory is unreachable (names, recipients of notifications): temporary.
            case BuildingBlocks.Identity.UserDirectoryUnavailableException:
                statusCode = HttpStatusCode.ServiceUnavailable; // 503
                message = "Không lấy được thông tin người dùng từ hệ thống tài khoản. Vui lòng thử lại sau ít phút.";
                context.Response.Headers.RetryAfter = "5";
                break;

            case BuildingBlocks.Models.OperationNotAllowedException notAllowed:
                statusCode = HttpStatusCode.Forbidden; // 403: a high-risk permission was revoked while the operation ran
                message = notAllowed.Message;
                break;

            case UnauthorizedAccessException:
                statusCode = HttpStatusCode.Unauthorized; // 401
                message = "Unauthorized access.";
                break;

            case ValidationException validateEx:
                statusCode = HttpStatusCode.BadRequest; // 400
                // The validators' own sentences, not FluentValidation's "Validation failed: -- Prop: ... Severity: Error".
                var errors = validateEx.Errors?.Select(e => e.ErrorMessage).Where(m => !string.IsNullOrWhiteSpace(m)).Distinct().ToList();
                message = errors is { Count: > 0 } ? string.Join(" ", errors) : validateEx.Message ?? "Validation failed.";
                break;

            case KeyNotFoundException notfoundEx:
                statusCode = HttpStatusCode.NotFound; // 404
                message = notfoundEx.Message ?? "Record not found.";
                break;

            case BuildingBlocks.Models.TimesheetLockedException lockedEx:
                statusCode = HttpStatusCode.Forbidden; // 403
                message = lockedEx.Message;
                break;

            // Two people saved the same row (a rule's Version): the later one reloads and retries.
            case DbUpdateConcurrencyException:
                statusCode = HttpStatusCode.Conflict; // 409
                message = "The data was changed by someone else. Reload and try again.";
                break;

            // Database errors: the provider message can contain SQL, table names or connection details.
            case DbUpdateException:
                statusCode = HttpStatusCode.BadRequest; // 400
                message = "The data could not be saved.";
                break;

            case DbException:
                statusCode = HttpStatusCode.BadRequest; // 400
                message = "A database error occurred.";
                break;

            default:
                statusCode = HttpStatusCode.InternalServerError; // 500
                message = "An unexpected error occurred.";
                break;
        }

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;

        var result = JsonSerializer.Serialize(new
        {
            error = message,
            statusCode = (int)statusCode,
            correlationId
        });

        return context.Response.WriteAsync(result);
    }
}
