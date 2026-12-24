using System.Text.RegularExpressions;
using MiPos.Application.Common.Exceptions;

namespace MiPos.Application.Catalog.Services;

internal static partial class ProductImageNormalizer
{
    internal const int MaxImageBytes = 2 * 1024 * 1024;

    private static readonly HashSet<string> AllowedMimeTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg",
        "image/jpg",
        "image/png",
        "image/webp"
    };

    public static string? Normalize(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        var value = raw.Trim();
        string? declaredMime = null;
        var payload = value;
        if (value.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
        {
            var match = DataUriRegex().Match(value);
            if (!match.Success)
            {
                throw InvalidFormat();
            }

            declaredMime = match.Groups["mime"].Value.ToLowerInvariant();
            if (!AllowedMimeTypes.Contains(declaredMime))
            {
                throw InvalidFormat();
            }

            payload = match.Groups["data"].Value;
        }

        payload = WhitespaceRegex().Replace(payload, string.Empty);
        var maxEncodedLength = 4 * ((MaxImageBytes + 2) / 3);
        if (payload.Length > maxEncodedLength)
        {
            throw TooLarge();
        }

        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(payload);
        }
        catch (FormatException)
        {
            throw InvalidFormat();
        }

        if (bytes.Length > MaxImageBytes)
        {
            throw TooLarge();
        }

        var detectedMime = DetectMime(bytes) ?? throw InvalidFormat();
        return $"data:{detectedMime};base64,{Convert.ToBase64String(bytes)}";
    }

    public static string? NormalizeForUpdate(string? raw, string? current) =>
        raw is null ? current : Normalize(raw);

    private static string? DetectMime(byte[] bytes)
    {
        if (bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
        {
            return "image/jpeg";
        }

        if (bytes.Length >= 8 && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47 &&
            bytes[4] == 0x0D && bytes[5] == 0x0A && bytes[6] == 0x1A && bytes[7] == 0x0A)
        {
            return "image/png";
        }

        if (bytes.Length >= 12 && bytes[0] == (byte)'R' && bytes[1] == (byte)'I' && bytes[2] == (byte)'F' &&
            bytes[3] == (byte)'F' && bytes[8] == (byte)'W' && bytes[9] == (byte)'E' && bytes[10] == (byte)'B' &&
            bytes[11] == (byte)'P')
        {
            return "image/webp";
        }

        return null;
    }

    private static BusinessValidationException InvalidFormat() =>
        new("Imagen inválida", "Adjunta una imagen JPG, PNG o WebP válida.");

    private static BusinessValidationException TooLarge() =>
        new("Imagen demasiado grande", "La imagen no puede superar 2 MB.");

    [GeneratedRegex(@"^data:(?<mime>image/[a-zA-Z0-9.+-]+);base64,(?<data>.+)$", RegexOptions.Singleline)]
    private static partial Regex DataUriRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();
}
