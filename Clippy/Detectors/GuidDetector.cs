using Clippy.Models;

namespace Clippy.Detectors;

public sealed class GuidDetector : IClipboardDetector
{
    public ClipboardItem? Detect(ClipboardContent content)
    {
        if (content.Kind != ClipboardContentKind.Text ||
            content.Text is null ||
            !Guid.TryParse(content.Text.Trim(), out _))
        {
            return null;
        }

        return new ClipboardItem(
            content,
            "GUID",
            content.Text.Trim(),
            canTransformGuid: true);
    }
}
