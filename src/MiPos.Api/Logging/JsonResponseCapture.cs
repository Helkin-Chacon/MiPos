using System.Text.Json;
using System.Text.Json.Nodes;

namespace MiPos.Api.Logging;

internal class JsonResponseCapture(HttpResponse response) : Stream
{
    private const int MaxBytes = 64 * 1024;
    private static readonly HashSet<string> SensitiveFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "accessToken", "refreshToken", "token", "password", "passwordHash", "secret",
        "authorization", "connectionString", "taxIdentification", "email", "phone", "address"
    };

    private readonly Stream destination = response.Body;
    private readonly MemoryStream buffer = new();
    private bool exceededLimit;

    public override bool CanRead => false;
    public override bool CanSeek => false;
    public override bool CanWrite => destination.CanWrite;
    public override long Length => throw new NotSupportedException();
    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    public override void Flush() => destination.Flush();
    public override Task FlushAsync(CancellationToken cancellationToken) => destination.FlushAsync(cancellationToken);
    public override int Read(byte[] bytes, int offset, int count) => throw new NotSupportedException();
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] bytes, int offset, int count) => Write(bytes.AsSpan(offset, count));

    public override void Write(ReadOnlySpan<byte> bytes)
    {
        destination.Write(bytes);
        Capture(bytes);
    }

    public override Task WriteAsync(byte[] bytes, int offset, int count, CancellationToken cancellationToken) =>
        WriteAsync(bytes.AsMemory(offset, count), cancellationToken).AsTask();

    public override async ValueTask WriteAsync(ReadOnlyMemory<byte> bytes, CancellationToken cancellationToken = default)
    {
        await destination.WriteAsync(bytes, cancellationToken);
        Capture(bytes.Span);
    }

    internal JsonElement? GetResponse()
    {
        if (exceededLimit || buffer.Length == 0)
        {
            return null;
        }

        try
        {
            buffer.Position = 0;
            var body = JsonNode.Parse(buffer);
            Redact(body);
            return JsonSerializer.SerializeToElement(body);
        }
        catch (JsonException)
        {
            return null;
        }
        catch (ArgumentException)
        {
            // A JSON object can contain duplicate keys, which JsonObject cannot represent.
            return null;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            buffer.Dispose();
        }

        base.Dispose(disposing);
    }

    private void Capture(ReadOnlySpan<byte> bytes)
    {
        var mediaType = response.ContentType?.Split(';', 2)[0];
        if (exceededLimit || mediaType is null ||
            !(mediaType.Equals("application/json", StringComparison.OrdinalIgnoreCase) ||
              mediaType.EndsWith("+json", StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        if (buffer.Length + bytes.Length > MaxBytes)
        {
            exceededLimit = true;
            return;
        }

        buffer.Write(bytes);
    }

    private static void Redact(JsonNode? node)
    {
        if (node is JsonObject properties)
        {
            foreach (var (name, value) in properties.ToArray())
            {
                if (SensitiveFields.Contains(name))
                {
                    properties[name] = "[REDACTED]";
                }
                else
                {
                    Redact(value);
                }
            }
        }
        else if (node is JsonArray items)
        {
            foreach (var item in items)
            {
                Redact(item);
            }
        }
    }
}
