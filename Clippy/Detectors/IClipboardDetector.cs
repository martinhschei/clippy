using Clippy.Models;

namespace Clippy.Detectors;

public interface IClipboardDetector
{
    ClipboardItem? Detect(ClipboardContent content);
}
