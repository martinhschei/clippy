using System.Text.Json;
using Clippy.Models;

namespace Clippy.Detectors;

public sealed class JsonDetector : IClipboardDetector
{
    private static readonly JsonSerializerOptions PrettifyOptions = new()
    {
        WriteIndented = true
    };

    public ClipboardItem? Detect(ClipboardContent content)
    {
        return content.Kind == ClipboardContentKind.Text &&
               content.Text is not null &&
               IsJson(content.Text)
            ? new ClipboardItem(content, "JSON", content.Text, canPrettifyJson: true)
            : null;
    }

    public static bool TryPrettify(string value, out string prettifiedJson)
    {
        if (TryParseStructuredJson(value, out var json))
        {
            prettifiedJson = JsonSerializer.Serialize(json, PrettifyOptions);
            return true;
        }

        prettifiedJson = string.Empty;
        return false;
    }

    public static bool TryMinify(string value, out string minifiedJson)
    {
        if (TryParseStructuredJson(value, out var json))
        {
            minifiedJson = JsonSerializer.Serialize(json);
            return true;
        }

        minifiedJson = string.Empty;
        return false;
    }

    private static bool IsJson(string value) =>
        TryParseStructuredJson(value, out _);

    private static bool TryParseStructuredJson(string value, out JsonElement json)
    {
        var candidate = value;

        for (var depth = 0; depth < 3; depth++)
        {
            try
            {
                using var document = JsonDocument.Parse(candidate);
                var root = document.RootElement;

                if (root.ValueKind is JsonValueKind.Object or JsonValueKind.Array)
                {
                    json = root.Clone();
                    return true;
                }

                if (root.ValueKind != JsonValueKind.String || root.GetString() is not { } nestedJson)
                {
                    break;
                }

                candidate = nestedJson;
            }
            catch (JsonException)
            {
                break;
            }
        }

        json = default;
        return false;
    }
}
