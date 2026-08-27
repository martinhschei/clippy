using System.Text.Json;
using Clippy.Models;

namespace Clippy.Detectors;

public sealed class JsonStringEncodedDetector : IClipboardDetector
{
    public ClipboardItem? Detect(ClipboardContent content)
    {
        if (content.Kind != ClipboardContentKind.Text ||
            content.Text is null ||
            !TryDecode(content.Text, out _))
        {
            return null;
        }

        return new ClipboardItem(
            content,
            "JSON String",
            content.Text,
            canDecodeJsonString: true);
    }

    public static bool TryDecode(string value, out string decodedText)
    {
        try
        {
            using var document = JsonDocument.Parse(value);
            if (document.RootElement.ValueKind != JsonValueKind.String ||
                document.RootElement.GetString() is not { } decodedValue)
            {
                decodedText = string.Empty;
                return false;
            }

            decodedText = decodedValue;
            return true;
        }
        catch (JsonException)
        {
            decodedText = string.Empty;
            return false;
        }
    }
}
