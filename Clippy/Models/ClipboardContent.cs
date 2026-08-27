using System.IO;
using System.Security.Cryptography;
using System.Windows.Media.Imaging;

namespace Clippy.Models;

public enum ClipboardContentKind
{
    Text,
    Image,
    Files
}

public sealed class ClipboardContent
{
    private ClipboardContent(
        ClipboardContentKind kind,
        string? text = null,
        BitmapSource? image = null,
        IReadOnlyList<string>? files = null)
    {
        Kind = kind;
        Text = text;
        Image = image;
        Files = files;
        ImageFingerprint = image is null ? null : CreateImageFingerprint(image);
    }

    public ClipboardContentKind Kind { get; }

    public string? Text { get; }

    public BitmapSource? Image { get; }

    public IReadOnlyList<string>? Files { get; }

    private string? ImageFingerprint { get; }

    public static ClipboardContent FromText(string text) =>
        new(ClipboardContentKind.Text, text: text);

    public static ClipboardContent FromImage(BitmapSource image) =>
        new(ClipboardContentKind.Image, image: image);

    public static ClipboardContent FromFiles(IReadOnlyList<string> files) =>
        new(ClipboardContentKind.Files, files: files);

    public bool IsEquivalentTo(ClipboardContent other)
    {
        if (Kind != other.Kind)
        {
            return false;
        }

        return Kind switch
        {
            ClipboardContentKind.Text => Text == other.Text,
            ClipboardContentKind.Image => ImageFingerprint == other.ImageFingerprint,
            ClipboardContentKind.Files when Files is not null && other.Files is not null =>
                Files.SequenceEqual(other.Files, StringComparer.OrdinalIgnoreCase),
            _ => false
        };
    }

    private static string CreateImageFingerprint(BitmapSource image)
    {
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));

        using var stream = new MemoryStream();
        encoder.Save(stream);
        return Convert.ToHexString(SHA256.HashData(stream.GetBuffer().AsSpan(0, (int)stream.Length)));
    }
}
