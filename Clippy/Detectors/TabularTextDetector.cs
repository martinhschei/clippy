using Clippy.Models;
using Clippy.Transformations;

namespace Clippy.Detectors;

public sealed class TabularTextDetector : IClipboardDetector
{
    public ClipboardItem? Detect(ClipboardContent content)
    {
        if (content.Kind != ClipboardContentKind.Text ||
            content.Text is not { } text ||
            !TabularTextTransformer.TryParse(text, out _, out _))
        {
            return null;
        }

        return new ClipboardItem(
            content,
            "Tabular Text",
            text,
            canTransformTabularText: true);
    }
}
