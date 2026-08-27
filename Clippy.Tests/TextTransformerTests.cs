using Clippy.Transformations;

namespace Clippy.Tests;

public sealed class TextTransformerTests
{
    [Theory]
    [InlineData("HTTPServer2 value", "httpServer2Value", "HttpServer2Value", "http_server_2_value")]
    [InlineData("héllo world", "hélloWorld", "HélloWorld", "héllo_world")]
    [InlineData("ПРИВЕТ мир", "приветМир", "ПриветМир", "привет_мир")]
    [InlineData("hello😀world", "helloWorld", "HelloWorld", "hello_world")]
    public void CaseConversionsPreserveUnicodeWords(
        string input,
        string camel,
        string pascal,
        string snake)
    {
        Assert.Equal(camel, TextTransformer.ToCamelCase(input));
        Assert.Equal(pascal, TextTransformer.ToPascalCase(input));
        Assert.Equal(snake, TextTransformer.ToSnakeCase(input));
        Assert.Equal(snake.Replace('_', '-'), TextTransformer.ToKebabCase(input));
    }

    [Theory]
    [InlineData("\r\n")]
    [InlineData("\n")]
    [InlineData("\r")]
    public void LineTransformationsPreserveOriginalLineEnding(string lineEnding)
    {
        var input = $"b{lineEnding}a{lineEnding}";

        Assert.Equal(
            $"a{lineEnding}b{lineEnding}",
            TextTransformer.SortLines(input));
        Assert.Equal(
            $"a{lineEnding}b{lineEnding}",
            TextTransformer.SortUniqueLines(
                $"b{lineEnding}a{lineEnding}a{lineEnding}"));
        Assert.Equal(
            $"a{lineEnding}b{lineEnding}",
            TextTransformer.RemoveDuplicateLines(
                $"a{lineEnding}a{lineEnding}b{lineEnding}"));
        Assert.Equal(
            $"a{lineEnding}b{lineEnding}",
            TextTransformer.RemoveEmptyLines(
                $"a{lineEnding} {lineEnding}b{lineEnding}"));
    }

    [Fact]
    public void LineSortingUsesStableDefinedCaseOrder()
    {
        Assert.Equal("A\na\nb", TextTransformer.SortLines("b\na\nA"));
        Assert.Equal("A\na\nb", TextTransformer.SortUniqueLines("b\na\na\nA"));
    }

    [Fact]
    public void DuplicateRemovalIsCaseSensitive()
    {
        Assert.Equal("a\nA", TextTransformer.RemoveDuplicateLines("a\na\nA"));
    }

    [Fact]
    public void RemovingEmptyLinesFromWhitespaceOnlyTextProducesEmptyText()
    {
        Assert.Equal(string.Empty, TextTransformer.RemoveEmptyLines("\r\n \r\n"));
    }

    [Fact]
    public void JoinAndWhitespaceTransformationsHandleMixedWhitespace()
    {
        Assert.Equal("a b", TextTransformer.JoinLines(" a \r\n\r\n b "));
        Assert.Equal("ab", TextTransformer.RemoveLineBreaks("a\r\nb"));
        Assert.Equal("a b c", TextTransformer.NormalizeWhitespace(" a\t b\r\nc "));
        Assert.Equal("a\r\nb\r\nc", TextTransformer.NormalizeLineEndings("a\rb\nc", "\r\n"));
        Assert.Equal("a\nb\nc", TextTransformer.NormalizeLineEndings("a\r\nb\rc", "\n"));
    }

    [Fact]
    public void UnicodeEscapingUsesUtf16EscapesAndRoundTripsEmoji()
    {
        Assert.Equal(@"\u0041\uD83D\uDE00", TextTransformer.EscapeUnicode("A😀"));
    }
}
