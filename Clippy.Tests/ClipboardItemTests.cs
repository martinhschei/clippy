using Clippy.Models;

namespace Clippy.Tests;

public sealed class ClipboardItemTests
{
    [Fact]
    public void TransformedItemRetainsOriginalTextAndCanReset()
    {
        var item = new ClipboardItem(
            ClipboardContent.FromText("original"),
            "Text",
            "transformed",
            canTransformText: true);

        Assert.Equal("original", item.OriginalText);
        Assert.True(item.CanReset);

        item.Preview = item.OriginalText!;

        Assert.False(item.CanReset);
    }

    [Fact]
    public void PreservedOriginalTextSurvivesReplacement()
    {
        var replacement = new ClipboardItem(
            ClipboardContent.FromText("encoded"),
            "Text",
            "encoded",
            canTransformText: true);

        replacement.PreserveOriginalText("original");

        Assert.Equal("original", replacement.OriginalText);
        Assert.True(replacement.CanReset);
    }

    [Fact]
    public void TransformationStateDisablesRepeatedDecodeAndLinks()
    {
        var item = new ClipboardItem(
            ClipboardContent.FromText("value"),
            "Encoded",
            "value",
            canDecodeBase64: true,
            linkUri: new Uri("https://example.com"));

        Assert.True(item.CanDecodeBase64);
        Assert.True(item.IsLink);

        item.IsTransformedText = true;

        Assert.False(item.CanDecodeBase64);
        Assert.False(item.IsLink);
    }
}
