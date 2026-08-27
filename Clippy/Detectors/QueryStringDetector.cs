using Clippy.Models;
using Clippy.Transformations;

namespace Clippy.Detectors;

public sealed class QueryStringDetector : IClipboardDetector
{
    public ClipboardItem? Detect(ClipboardContent content)
    {
        if (content.Kind != ClipboardContentKind.Text || content.Text is not { } text)
        {
            return null;
        }

        var candidate = text.Trim();
        var looksLikeQueryString =
            (candidate.StartsWith('?') ||
             candidate.Contains('&') ||
             candidate.Contains('\n') ||
             IsSingleParameter(candidate));

        if (!looksLikeQueryString ||
            !QueryStringTransformer.TryParse(text, out _))
        {
            return null;
        }

        return new ClipboardItem(
            content,
            "Query String",
            text,
            canTransformQueryString: true);
    }

    private static bool IsSingleParameter(string value)
    {
        var separatorIndex = value.IndexOf('=');
        return separatorIndex > 0 &&
               !value[..separatorIndex].Any(char.IsWhiteSpace);
    }
}
