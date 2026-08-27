using Clippy.Models;

namespace Clippy.Detectors;

public sealed class DefaultClipboardDetector : IClipboardDetector
{
    public ClipboardItem? Detect(ClipboardContent content)
    {
        return content.Kind switch
        {
            ClipboardContentKind.Text when content.Text is not null =>
                new ClipboardItem(content, "Text", content.Text, canTransformText: true),
            ClipboardContentKind.Image when content.Image is not null =>
                new ClipboardItem(content, "Image", "Copied image", content.Image),
            ClipboardContentKind.Files when content.Files is not null =>
                new ClipboardItem(content, "Files", string.Join(Environment.NewLine, content.Files)),
            _ => null
        };
    }
}
