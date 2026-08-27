using Clippy.Detectors;
using Clippy.Models;

namespace Clippy.Tests;

public sealed class DetectorPipelineTests
{
    public static TheoryData<string, string> DetectionCases => new()
    {
        {
            "eyJhbGciOiJub25lIiwidHlwIjoiSldUIn0.eyJzdWIiOiIxMjMifQ.",
            "JWT"
        },
        { "1700000000", "Timestamp" },
        { "00112233-4455-6677-8899-aabbccddeeff", "GUID" },
        { "YQ==", "Base64" },
        { "https://example.com?a=1", "URL" },
        { "a=1&b=2", "Query String" },
        { "test@example.com", "Email" },
        { "{\"a\":1}", "JSON" },
        { "\"plain text\"", "JSON String" },
        { "<root />", "XML" },
        {
            """
            Mode   Name
            ----   ----
            d----  example
            """,
            "Tabular Text"
        },
        {
            """
            d-----        17.11.2025     10:44                ai-chat-gui
            d-----        05.02.2026     13:22                apiway
            d-----        17.06.2025     15:30                assistants-api
            """,
            "Tabular Text"
        },
        { @"\u0041", "Unicode Escaped" },
        { "41", "Hex" },
        { "&lt;root&gt;", "HTML Encoded" },
        { "hello%20world", "URL Encoded" },
        { "plain text", "Text" }
    };

    [Theory]
    [MemberData(nameof(DetectionCases))]
    public void DefaultPipelineClassifiesSupportedContent(string input, string expectedKind)
    {
        var item = ClipboardDetectorPipeline.CreateDefault()
            .Detect(ClipboardContent.FromText(input));

        Assert.NotNull(item);
        Assert.Equal(expectedKind, item.Kind);
    }

    [Fact]
    public void NestedJsonStringUsesJsonFormattingBeforeJsonStringDecoding()
    {
        var item = ClipboardDetectorPipeline.CreateDefault()
            .Detect(ClipboardContent.FromText("\"{\\\"a\\\":1}\""));

        Assert.NotNull(item);
        Assert.Equal("JSON", item.Kind);
    }

    [Fact]
    public void ShortBase64WinsOverSingleParameterQueryDetection()
    {
        var item = ClipboardDetectorPipeline.CreateDefault()
            .Detect(ClipboardContent.FromText("YQ=="));

        Assert.NotNull(item);
        Assert.True(item.CanDecodeBase64);
        Assert.False(item.CanTransformQueryString);
    }
}
