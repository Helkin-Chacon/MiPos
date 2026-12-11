using System.Security.Claims;
using System.Text.Json;
using Microsoft.IdentityModel.JsonWebTokens;
using MiPos.Api.Responses;

namespace MiPos.Api.Logging;

internal class OperationalLog
{
    public Guid? UserId { get; set; }
    public string? TraceId { get; set; }
    public required string Category { get; set; }
    public DateTimeOffset LogDateTime { get; set; }
    public DateTimeOffset? DeviceDateTime { get; set; }

    internal static Guid? GetUserId(HttpContext context)
    {
        return context.User.Identity?.IsAuthenticated == true &&
            Guid.TryParse(context.User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var userId)
            ? userId
            : null;
    }

    internal void SetRequestContext(HttpContext context)
    {
        UserId = GetUserId(context);
        TraceId = ApiError.GetTraceId(context);
        LogDateTime = DateTimeOffset.UtcNow;
    }
}

internal class ApiRequestLog : OperationalLog
{
    public string? ServiceName { get; set; }
    public double ExecutionTimeMs { get; set; }
    public JsonElement? Response { get; set; }
    public int StatusCodeResponse { get; set; }
}

internal class OperationalEventLog : OperationalLog
{
    public string? AppEvent { get; set; }
    public string? Exception { get; set; }
    public string? Message { get; set; }
    public string? StackTrace { get; set; }
    public string? RelatedTraceId { get; set; }
}
