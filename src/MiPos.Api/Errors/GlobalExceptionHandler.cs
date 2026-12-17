using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using MiPos.Api.Logging;
using MiPos.Api.Responses;
using MiPos.Application.Common.Exceptions;
using Npgsql;

namespace MiPos.Api.Errors;

internal class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger,
    OperationalLogWriter writer) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (!httpContext.Request.Path.StartsWithSegments("/api"))
        {
            return false;
        }

        var (status, title, message) = exception switch
        {
            BadHttpRequestException { StatusCode: StatusCodes.Status400BadRequest } error =>
                (StatusCodes.Status400BadRequest, "Solicitud inválida", error.Message),
            ForbiddenException error =>
                (StatusCodes.Status403Forbidden, "Acceso denegado", error.Message),
            NotFoundException error =>
                (StatusCodes.Status404NotFound, error.Title, error.Message),
            ConflictException error =>
                (StatusCodes.Status409Conflict, error.Title, error.Message),
            DbUpdateConcurrencyException or
            PostgresException { SqlState: PostgresErrorCodes.SerializationFailure } or
            DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.SerializationFailure } } =>
                (StatusCodes.Status409Conflict, "Versión desactualizada",
                    "El registro cambió. Consulta la versión actual antes de volver a actualizarlo."),
            BusinessValidationException error =>
                (StatusCodes.Status422UnprocessableEntity, error.Title, error.Message),
            _ => (StatusCodes.Status500InternalServerError, "Error interno del servidor",
                "Ocurrió un error inesperado al procesar la solicitud.")
        };

        var apiError = ApiError.FromRequest(httpContext, title, message);
        if (status == StatusCodes.Status500InternalServerError && !writer.Enabled)
        {
            logger.LogError("Unexpected exception {ExceptionType}. TraceId: {TraceId}",
                exception.GetType().FullName, apiError.TraceId);
        }
        else if (status == StatusCodes.Status500InternalServerError)
        {
            var frames = new StackTrace(exception, fNeedFileInfo: false).GetFrames()
                .Take(20)
                .Select(frame => frame.GetMethod())
                .OfType<System.Reflection.MethodBase>()
                .Select(method => $"{method.DeclaringType?.FullName}.{method.Name}");
            var entry = new OperationalEventLog
            {
                Category = "ApiException",
                Exception = exception.GetType().FullName,
                Message = message,
                StackTrace = string.Join(Environment.NewLine, frames)
            };
            entry.SetRequestContext(httpContext);
            writer.TryWrite(entry);
        }

        httpContext.Response.StatusCode = status;
        await httpContext.Response.WriteAsJsonAsync(new ApiResponse<object> { Error = apiError }, cancellationToken);

        return true;
    }
}
