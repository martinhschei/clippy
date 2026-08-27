using Clippy.Models;

namespace Clippy.Detectors;

public sealed class UrlDetector : IClipboardDetector
{
    public ClipboardItem? Detect(ClipboardContent content)
    {
        if (content.Kind != ClipboardContentKind.Text || content.Text is null)
        {
            return null;
        }

        var candidate = content.Text.Trim();
        if (!Uri.TryCreate(candidate, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) ||
            string.IsNullOrWhiteSpace(uri.Host))
        {
            return null;
        }

        return new ClipboardItem(
            content,
            "URL",
            candidate,
            linkUri: uri);
    }
}
