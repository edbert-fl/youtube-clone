using Microsoft.AspNetCore.Diagnostics;
using YouTubeClone.Application.Common;

namespace YouTubeClone.Api.Infrastructure;

public sealed class ApplicationExceptionHandler(ILogger<ApplicationExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is UnauthorizedAccessException)
        {
            logger.LogWarning(exception, "Unauthorized: {Message}", exception.Message);
            await Results.Problem(
                    title: exception.Message,
                    statusCode: StatusCodes.Status401Unauthorized)
                .ExecuteAsync(httpContext);
            return true;
        }

        if (exception is not AppException appException)
        {
            return false;
        }

        var (status, title) = appException switch
        {
            NotFoundException => (StatusCodes.Status404NotFound, appException.Message),
            ForbiddenException => (StatusCodes.Status403Forbidden, appException.Message),
            ConflictException => (StatusCodes.Status409Conflict, appException.Message),
            ValidationException => (StatusCodes.Status400BadRequest, appException.Message),
            _ => (StatusCodes.Status400BadRequest, appException.Message)
        };

        logger.LogWarning(exception, "Application error {Status}: {Message}", status, title);

        await Results.Problem(
            title: title,
            statusCode: status,
            extensions: new Dictionary<string, object?> { ["type"] = appException.GetType().Name })
            .ExecuteAsync(httpContext);

        return true;
    }
}
