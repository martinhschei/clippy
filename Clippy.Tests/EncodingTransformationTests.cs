using Clippy.Detectors;
using Clippy.Transformations;

namespace Clippy.Tests;

public sealed class EncodingTransformationTests
{
    [Theory]
    [InlineData("a")]
    [InlineData("hello")]
    [InlineData("héllo 😀")]
    [InlineData("line 1\r\nline 2")]
    public void Base64RoundTripsUtf8Text(string value)
    {
        var encoded = EncodingTransformer.ToBase64(value);

        Assert.True(Base64Detector.TryDecode(encoded, out var decoded));
        Assert.Equal(value, decoded);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("////")]
    [InlineData("AA==")]
    public void Base64RejectsEmptyMalformedOrNonTextValues(string value)
    {
        Assert.False(Base64Detector.TryDecode(value, out _));
    }

    [Theory]
    [InlineData("hello world/æ")]
    [InlineData("a+b=c&d")]
    [InlineData("100%")]
    public void UrlEncodingRoundTripsRfc3986Components(string value)
    {
        var encoded = EncodingTransformer.ToUrlEncoded(value);

        Assert.True(UrlEncodedDetector.TryDecode(encoded, out var decoded));
        Assert.Equal(value, decoded);
    }

    [Fact]
    public void UrlDecoderDoesNotTreatBarePlusAsFormEncoding()
    {
        Assert.False(UrlEncodedDetector.TryDecode("C++", out _));
    }

    [Theory]
    [InlineData("<p>æ & test</p>")]
    [InlineData("\"quoted\"")]
    public void HtmlEncodingRoundTrips(string value)
    {
        var encoded = EncodingTransformer.ToHtmlEncoded(value);

        Assert.True(HtmlEncodedDetector.TryDecode(encoded, out var decoded));
        Assert.Equal(value, decoded);
    }

    [Theory]
    [InlineData("A😀")]
    [InlineData("héllo")]
    public void UnicodeEscapesRoundTrip(string value)
    {
        var encoded = EncodingTransformer.ToUnicodeEscaped(value);

        Assert.True(UnicodeEscapedDetector.TryDecode(encoded, out var decoded));
        Assert.Equal(value, decoded);
    }

    [Theory]
    [InlineData(@"\uD83D")]
    [InlineData(@"\uDE00")]
    public void UnicodeDecoderRejectsUnpairedSurrogates(string value)
    {
        Assert.False(UnicodeEscapedDetector.TryDecode(value, out _));
    }

    [Theory]
    [InlineData("line\n\"quoted\"")]
    [InlineData("😀")]
    public void JsonStringsRoundTrip(string value)
    {
        var encoded = EncodingTransformer.ToJsonString(value);

        Assert.True(JsonStringEncodedDetector.TryDecode(encoded, out var decoded));
        Assert.Equal(value, decoded);
    }

    [Theory]
    [InlineData("a")]
    [InlineData("héllo 😀")]
    public void HexRoundTripsUtf8Text(string value)
    {
        var encoded = EncodingTransformer.ToHex(value);

        Assert.True(HexDetector.TryDecode(encoded, out var decoded));
        Assert.Equal(value, decoded);
    }

    [Fact]
    public void HexDecoderAcceptsMultilineWhitespace()
    {
        Assert.True(HexDetector.TryDecode("68  C3\r\nA9", out var decoded));
        Assert.Equal("hé", decoded);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("GG")]
    [InlineData("FF")]
    public void HexRejectsMalformedOrNonUtf8Values(string value)
    {
        Assert.False(HexDetector.TryDecode(value, out _));
    }
}
