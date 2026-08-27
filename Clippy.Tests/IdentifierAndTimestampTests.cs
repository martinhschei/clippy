using Clippy.Detectors;
using Clippy.Transformations;

namespace Clippy.Tests;

public sealed class IdentifierAndTimestampTests
{
    [Theory]
    [InlineData("D", false, "00112233-4455-6677-8899-aabbccddeeff")]
    [InlineData("N", false, "00112233445566778899aabbccddeeff")]
    [InlineData("B", false, "{00112233-4455-6677-8899-aabbccddeeff}")]
    [InlineData("D", true, "00112233-4455-6677-8899-AABBCCDDEEFF")]
    public void FormatsGuids(string format, bool uppercase, string expected)
    {
        Assert.True(GuidTransformer.TryFormat(
            "00112233-4455-6677-8899-AABBCCDDEEFF",
            format,
            uppercase,
            out var actual));
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void RejectsInvalidGuids()
    {
        Assert.False(GuidTransformer.TryFormat("not-a-guid", "D", false, out _));
    }

    [Theory]
    [InlineData("1700000000", "2023-11-14T22:13:20.0000000Z")]
    [InlineData("1700000000000", "2023-11-14T22:13:20.0000000Z")]
    [InlineData("638397614450000000", "2024-01-02T03:04:05.0000000Z")]
    [InlineData("2024-01-02T04:04:05+01:00", "2024-01-02T03:04:05.0000000Z")]
    public void ParsesSupportedTimestampFormats(string input, string expectedUtc)
    {
        Assert.True(TimestampDetector.TryParse(input, out var timestamp));
        Assert.Equal(expectedUtc, TimestampTransformer.ToUtcIso8601(timestamp));
    }

    [Fact]
    public void TimestampOutputsRoundTrip()
    {
        var timestamp = new DateTimeOffset(2024, 1, 2, 3, 4, 5, TimeSpan.Zero);

        Assert.True(TimestampDetector.TryParse(
            TimestampTransformer.ToUtcIso8601(timestamp),
            out var utc));
        Assert.True(TimestampDetector.TryParse(
            TimestampTransformer.ToUnixSeconds(timestamp),
            out var seconds));
        Assert.True(TimestampDetector.TryParse(
            TimestampTransformer.ToUnixMilliseconds(timestamp),
            out var milliseconds));
        Assert.True(TimestampDetector.TryParse(
            TimestampTransformer.ToTicks(timestamp),
            out var ticks));
        Assert.Equal(timestamp, utc);
        Assert.Equal(timestamp, seconds);
        Assert.Equal(timestamp, milliseconds);
        Assert.Equal(timestamp, ticks);
        Assert.Equal(
            timestamp.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss zzz"),
            TimestampTransformer.ToLocalTime(timestamp));
    }

    [Fact]
    public void NineteenDigitTimestampIsExplicitlyInterpretedAsDotNetTicks()
    {
        const string ticksValue = "1700000000000000000";

        Assert.True(TimestampDetector.TryParse(ticksValue, out var timestamp));
        Assert.Equal(ticksValue, TimestampTransformer.ToTicks(timestamp));
    }

    [Theory]
    [InlineData("")]
    [InlineData("123")]
    [InlineData("2024-01-02")]
    [InlineData("not-a-date")]
    public void RejectsUnsupportedOrAmbiguousTimestamps(string input)
    {
        Assert.False(TimestampDetector.TryParse(input, out _));
    }
}
