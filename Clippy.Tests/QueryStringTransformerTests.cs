using System.Text.Json;
using Clippy.Transformations;

namespace Clippy.Tests;

public sealed class QueryStringTransformerTests
{
    [Fact]
    public void ParsesDuplicateKeysEmptyValuesAndReservedCharacters()
    {
        Assert.True(QueryStringTransformer.TryParse(
            "?a=1&a=&b=hello+world&c=x%26y%3Dz",
            out var parameters));

        Assert.Equal(
        [
            new KeyValuePair<string, string>("a", "1"),
            new KeyValuePair<string, string>("a", string.Empty),
            new KeyValuePair<string, string>("b", "hello world"),
            new KeyValuePair<string, string>("c", "x&y=z")
        ],
        parameters);
    }

    [Theory]
    [InlineData("a=x%26y&b=line%0Abreak&c=100%25")]
    [InlineData("key%3Dpart=value%3Dpart")]
    [InlineData("unicode=h%C3%A9llo%20%F0%9F%98%80")]
    public void PrettyOutputRebuildsToEquivalentQuery(string input)
    {
        Assert.True(QueryStringTransformer.TryPrettyPrint(input, out var pretty));
        Assert.True(QueryStringTransformer.TryBuild(pretty, out var rebuilt));
        Assert.True(QueryStringTransformer.TryParse(input, out var expected));
        Assert.True(QueryStringTransformer.TryParse(rebuilt, out var actual));
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void ConvertsDuplicateQueryValuesToJsonArrays()
    {
        Assert.True(QueryStringTransformer.TryConvertToJson(
            "a=1&a=2&enabled=true&missing=null&id=00123",
            out var json));

        using var document = JsonDocument.Parse(json);
        Assert.Equal(JsonValueKind.Array, document.RootElement.GetProperty("a").ValueKind);
        Assert.Equal(1, document.RootElement.GetProperty("a")[0].GetInt32());
        Assert.True(document.RootElement.GetProperty("enabled").GetBoolean());
        Assert.Equal(JsonValueKind.Null, document.RootElement.GetProperty("missing").ValueKind);
        Assert.Equal("00123", document.RootElement.GetProperty("id").GetString());
    }

    [Fact]
    public void ConvertsJsonArraysAndScalarsToQueryParameters()
    {
        Assert.True(QueryStringTransformer.TryBuildFromJson(
            "{\"a\":[1,2],\"enabled\":true,\"missing\":null,\"nested\":{\"x\":1}}",
            out var query));

        Assert.Equal(
            "a=1&a=2&enabled=true&missing=&nested=%7B%22x%22%3A1%7D",
            query);
    }

    [Theory]
    [InlineData("")]
    [InlineData("plain text")]
    [InlineData("=value")]
    [InlineData("a=1&broken")]
    public void RejectsInvalidQueries(string input)
    {
        Assert.False(QueryStringTransformer.TryParse(input, out _));
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("\"value\"")]
    [InlineData("{broken")]
    public void RejectsInvalidJsonToQueryInputs(string input)
    {
        Assert.False(QueryStringTransformer.TryBuildFromJson(input, out _));
    }
}
