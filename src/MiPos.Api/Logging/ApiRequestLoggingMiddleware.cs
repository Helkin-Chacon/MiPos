using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Controllers;
using MiPos.Api.Controllers;
using MiPos.Api.Responses;

namespace MiPos.Api.Logging;

internal class ApiRequestLoggingMiddleware(RequestDelegate next, ILogger<ApiRequestLoggingMiddleware> logger)
{
    private static readonly JsonSerializerOptions DebugJsonOptions = new() { WriteIndented = true };
    private static readonly string[] DebugHeaderNames = ["Accept", "Content-Type", "X-Device-DateTime"];

    private static readonly string[] DeviceDateTimeFormats =
    [
        "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'",
        "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFzzz"
    ];

    public async Task InvokeAsync(HttpContext context, OperationalLogWriter writer)
    {
        if (!context.Request.Path.StartsWithSegments("/api"))
        {
            await next(context);
            return;
        }

        var action = context.GetEndpoint()?.Metadata.GetMetadata<ControllerActionDescriptor>();
        var traceId = ApiError.GetTraceId(context);
        context.Response.OnStarting(() =>
        {
            context.Response.Headers["X-Trace-Id"] = traceId;
            return Task.CompletedTask;
        });
        var originalBody = context.Response.Body;
        using var capture = action?.ControllerTypeInfo.AsType() == typeof(AuthController)
            ? null
            : new JsonResponseCapture(context.Response);
        if (capture is not null)
        {
            context.Response.Body = capture;
        }

        var startedAt = Stopwatch.GetTimestamp();
        try
        {
            await next(context);
        }
        finally
        {
            if (capture is not null)
            {
                context.Response.Body = originalBody;
            }

            var entry = new ApiRequestLog
            {
                Category = "ApiRequest",
                DeviceDateTime = GetDeviceDateTime(context.Request),
                ServiceName = action is null ? null : $"{action.ControllerName}/{action.ActionName}",
                ExecutionTimeMs = Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds,
                Response = capture?.GetResponse(),
                StatusCodeResponse = context.Response.StatusCode
            };
            entry.SetRequestContext(context);
            writer.TryWrite(entry);

            if (logger.IsEnabled(LogLevel.Debug))
            {
                WriteDebug(context.Request, entry);
            }
        }
    }

    private void WriteDebug(HttpRequest request, ApiRequestLog entry)
    {
        var headers = string.Join(Environment.NewLine, DebugHeaderNames
            .Where(request.Headers.ContainsKey)
            .Select(name => $"  {name}: {request.Headers[name]}"));

        var response = entry.Response is { } body ? JsonSerializer.Serialize(body, DebugJsonOptions) : "null";

        Console.WriteLine(
            $"""

            ============== API REQUEST ==============
            Uri: {request.Method} {request.Path}
            StatusCodeResponse: {entry.StatusCodeResponse}

            Headers:
            {(headers.Length == 0 ? "  (none)" : headers)}

            Response:
            {response}
            ============= END API REQUEST ===========

            """);
    }

    private static DateTimeOffset? GetDeviceDateTime(HttpRequest request)
    {
        var values = request.Headers["X-Device-DateTime"];
        return values.Count == 1 &&
            DateTimeOffset.TryParseExact(values[0], DeviceDateTimeFormats, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var deviceDateTime)
            ? deviceDateTime
            : null;
    }
}
