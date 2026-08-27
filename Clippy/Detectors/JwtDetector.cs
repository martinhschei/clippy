using System.Text;
using System.Text.Json;
using Clippy.Models;

namespace Clippy.Detectors;

public sealed class JwtDetector : IClipboardDetector
{
    private static readonly UTF8Encoding StrictUtf8 = new(
        encoderShouldEmitUTF8Identifier: false,
        throwOnInvalidBytes: true);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public ClipboardItem? Detect(ClipboardContent content)
    {
        if (content.Kind != ClipboardContentKind.Text ||
            content.Text is null ||
            !TryDecode(content.Text, out _, out _))
        {
            return null;
        }

        return new ClipboardItem(
            content,
            "JWT",
            content.Text.Trim(),
            canDecodeJwt: true);
    }

    public static bool TryDecode(
        string value,
        out string decodedHeader,
        out string decodedPayload)
    {
        var segments = value.Trim().Split('.');
        if (segments.Length != 3 ||
            !TryDecodeJsonSegment(segments[0], out decodedHeader) ||
            !TryDecodeJsonSegment(segments[1], out decodedPayload))
        {
            decodedHeader = string.Empty;
            decodedPayload = string.Empty;
            return false;
        }

        return true;
    }

    private static bool TryDecodeJsonSegment(string segment, out string decodedJson)
    {
        var base64 = segment
            .Replace('-', '+')
            .Replace('_', '/');

        base64 = (base64.Length % 4) switch
        {
            2 => $"{base64}==",
            3 => $"{base64}=",
            _ => base64
        };

        try
        {
            var bytes = Convert.FromBase64String(base64);
            var jsonText = StrictUtf8.GetString(bytes);
            using var document = JsonDocument.Parse(jsonText);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                decodedJson = string.Empty;
                return false;
            }

            decodedJson = JsonSerializer.Serialize(document.RootElement, JsonOptions);
            return true;
        }
        catch (FormatException)
        {
            decodedJson = string.Empty;
            return false;
        }
        catch (DecoderFallbackException)
        {
            decodedJson = string.Empty;
            return false;
        }
        catch (JsonException)
        {
            decodedJson = string.Empty;
            return false;
        }
    }
}
