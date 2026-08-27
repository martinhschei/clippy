using Clippy.Models;

namespace Clippy.Detectors;

public sealed class ClipboardDetectorPipeline(IEnumerable<IClipboardDetector> detectors)
{
    private readonly IReadOnlyList<IClipboardDetector> _detectors = detectors.ToArray();

    public static ClipboardDetectorPipeline CreateDefault() => new(
    [
        new JwtDetector(),
        new TimestampDetector(),
        new GuidDetector(),
        new Base64Detector(),
        new UrlDetector(),
        new QueryStringDetector(),
        new EmailDetector(),
        new JsonDetector(),
        new JsonStringEncodedDetector(),
        new XmlDetector(),
        new TabularTextDetector(),
        new UnicodeEscapedDetector(),
        new HexDetector(),
        new HtmlEncodedDetector(),
        new UrlEncodedDetector(),
        new DefaultClipboardDetector()
    ]);

    public ClipboardItem? Detect(ClipboardContent content)
    {
        foreach (var detector in _detectors)
        {
            var item = detector.Detect(content);
            if (item is not null)
            {
                return item;
            }
        }

        return null;
    }
}
