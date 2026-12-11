using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using MiPos.Api.Logging;
using MiPos.Api.Responses;

namespace MiPos.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/telemetry")]
public class TelemetryController : ControllerBase
{
    [HttpPost("events")]
    [EndpointName("WriteEvent")]
    [EnableRateLimiting("AppTelemetry")]
    [RequestSizeLimit(32 * 1024)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status503ServiceUnavailable)]
    public IActionResult WriteEvent(AppLogRequest request)
    {
        var writer = HttpContext.RequestServices.GetRequiredService<OperationalLogWriter>();
        if (!writer.Enabled)
        {
            return NotFound(new ApiResponse<object>
            {
                Error = ApiError.FromRequest(HttpContext, "Telemetría deshabilitada",
                    "Este servidor tiene deshabilitados los logs operativos.")
            });
        }

        var entry = new OperationalEventLog
        {
            Category = request.Category,
            DeviceDateTime = request.DeviceDateTime?.ToUniversalTime(),
            AppEvent = request.AppEvent,
            Exception = request.Exception,
            Message = request.Message,
            StackTrace = request.StackTrace,
            RelatedTraceId = request.RelatedTraceId
        };
        entry.SetRequestContext(HttpContext);
        if (writer.TryWrite(entry))
        {
            return NoContent();
        }

        return StatusCode(StatusCodes.Status503ServiceUnavailable, new ApiResponse<object>
        {
            Error = ApiError.FromRequest(HttpContext, "Telemetría no disponible", "Intenta enviar el evento más tarde.")
        });
    }
}
