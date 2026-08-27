using System.Text.Json;
using System.Xml.Linq;
using Clippy.Detectors;
using Clippy.Transformations;

namespace Clippy.Tests;

public sealed class StructuredTransformationTests
{
    [Theory]
    [InlineData("{\"b\":2,\"a\":[1]}")]
    [InlineData("[{\"a\":1},true,null]")]
    [InlineData("\"{\\\"nested\\\":true}\"")]
    public void JsonPrettifyAndMinifyPreserveStructuredValue(string input)
    {
        Assert.True(JsonDetector.TryPrettify(input, out var pretty));
        Assert.True(JsonDetector.TryMinify(pretty, out var minified));

        using var expected = JsonDocument.Parse(UnwrapNestedJson(input));
        using var actual = JsonDocument.Parse(minified);
        Assert.Equal(expected.RootElement.ToString(), actual.RootElement.ToString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("plain text")]
    [InlineData("\"plain JSON string\"")]
    [InlineData("{broken")]
    public void JsonFormattingRejectsNonStructuredInput(string input)
    {
        Assert.False(JsonDetector.TryPrettify(input, out _));
        Assert.False(JsonDetector.TryMinify(input, out _));
    }

    [Fact]
    public void XmlFormattingPreservesDeclarationAndDocumentContent()
    {
        const string input =
            "<?xml version=\"1.0\" encoding=\"utf-8\"?>" +
            "<root xmlns=\"urn:test\"><!--note--><item><![CDATA[a < b]]></item></root>";

        Assert.True(XmlDetector.TryPrettify(input, out var pretty));
        Assert.StartsWith("<?xml version=\"1.0\" encoding=\"utf-8\"?>", pretty);
        Assert.True(XmlDetector.TryMinify(pretty, out var minified));
        Assert.StartsWith("<?xml version=\"1.0\" encoding=\"utf-8\"?>", minified);

        Assert.True(TryParseSecurely(input, out var expected));
        Assert.True(TryParseSecurely(minified, out var actual));
        Assert.True(XNode.DeepEquals(expected, actual));
    }

    [Fact]
    public void XmlFormattingPreservesMixedContent()
    {
        const string input = "<p>Hello <b>world</b> !</p>";

        Assert.True(XmlDetector.TryMinify(input, out var minified));
        Assert.Equal(input, minified);
    }

    [Fact]
    public void XmlFormattingRejectsDtds()
    {
        const string input =
            "<!DOCTYPE root [<!ENTITY xxe SYSTEM \"file:///c:/windows/win.ini\">]>" +
            "<root>&xxe;</root>";

        Assert.False(XmlDetector.TryPrettify(input, out _));
        Assert.False(XmlDetector.TryMinify(input, out _));
    }

    private static string UnwrapNestedJson(string input)
    {
        using var document = JsonDocument.Parse(input);
        return document.RootElement.ValueKind == JsonValueKind.String
            ? document.RootElement.GetString()!
            : input;
    }

    private static bool TryParseSecurely(string input, out XDocument document)
    {
        try
        {
            document = XDocument.Parse(input, LoadOptions.PreserveWhitespace);
            return true;
        }
        catch
        {
            document = new XDocument();
            return false;
        }
    }
}
