using System.Globalization;
using Microsoft.Extensions.Primitives;

namespace MiPos.Api.Operations;

public class OperationContext(IHttpContextAccessor accessor)
{
    internal const string BusinessHeader = "X-Business-Id";
    internal const string BranchHeader = "X-Branch-Id";

    internal const string DeviceDateTimeHeader = "X-Device-DateTime";

    private static readonly string[] DeviceDateTimeFormats =
    [
        "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'",
        "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFzzz"
    ];

    private readonly Lazy<Guid?> businessId = new(() => ReadId(accessor, BusinessHeader));
    private readonly Lazy<Guid?> branchId = new(() => ReadId(accessor, BranchHeader));

    public Guid? BusinessId => businessId.Value;
    public Guid? BranchId => branchId.Value;

    public Guid RequireBusinessId() =>
        BusinessId ?? throw new BadHttpRequestException($"Envía el encabezado {BusinessHeader}.");

    public Guid RequireBranchId() =>
        BranchId ?? throw new BadHttpRequestException($"Envía el encabezado {BranchHeader}.");

    internal static DateTimeOffset? ReadDeviceDateTime(StringValues values) =>
        values.Count == 1 &&
        DateTimeOffset.TryParseExact(values[0], DeviceDateTimeFormats, CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var deviceDateTime)
            ? deviceDateTime
            : null;

    public DateTime RequireDeviceDateTime() =>
        ReadDeviceDateTime(accessor.HttpContext?.Request.Headers[DeviceDateTimeHeader] ?? default)?.UtcDateTime
        ?? throw new BadHttpRequestException($"Envía el encabezado {DeviceDateTimeHeader} en formato ISO 8601 con zona horaria.");

    private static Guid? ReadId(IHttpContextAccessor accessor, string name)
    {
        var context = accessor.HttpContext
            ?? throw new InvalidOperationException("No HTTP request is available.");

        if (!context.Request.Headers.TryGetValue(name, out var value) ||
            (value.Count == 1 && string.IsNullOrWhiteSpace(value[0])))
        {
            return null;
        }

        if (value.Count != 1 || !Guid.TryParse(value[0], out var id) || id == Guid.Empty)
        {
            throw new BadHttpRequestException($"El encabezado {name} debe contener un UUID válido.");
        }

        return id;
    }
}
