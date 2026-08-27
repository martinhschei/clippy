using System.Text.Json;
using System.Xml.Linq;
using Clippy.Transformations;

namespace Clippy.Tests;

public sealed class TabularTextTransformerTests
{
    private const string PowerShellTable =
        """
        Mode                 LastWriteTime         Length Name
        ----                 -------------         ------ ----
        d-----        17.11.2025     10:44                ai-chat-gui
        -a----        05.02.2026     13:22           1234 report,final.txt
        """;

    private const string HeaderlessTable =
        """
        d-----        17.11.2025     10:44                ai-chat-gui
        d-----        05.02.2026     13:22                apiway
        d-----        17.06.2025     15:30                assistants-api
        d-----        23.10.2025     10:00                auth-grant-manager
        """;

    [Fact]
    public void ParsesFixedWidthTableIncludingEmptyCells()
    {
        Assert.True(TabularTextTransformer.TryParse(
            PowerShellTable,
            out var headers,
            out var rows));

        Assert.Equal(["Mode", "LastWriteTime", "Length", "Name"], headers);
        Assert.Equal(
            ["d-----", "17.11.2025     10:44", "", "ai-chat-gui"],
            rows[0]);
        Assert.Equal("1234", rows[1][2]);
    }

    [Fact]
    public void ParsesGenericTableWithRightAlignedValuesAndMultiwordHeader()
    {
        const string table =
            """
            Product Qty Unit Price
            ------- --- ----------
            Apples    2       1.25
            Bananas  12       0.75
            """;

        Assert.True(TabularTextTransformer.TryParse(
            table,
            out var headers,
            out var rows));

        Assert.Equal(["Product", "Qty", "Unit Price"], headers);
        Assert.Equal(["Apples", "2", "1.25"], rows[0]);
        Assert.Equal(["Bananas", "12", "0.75"], rows[1]);
    }

    [Fact]
    public void ParsesHeaderlessFixedWidthTableWithGeneratedHeaders()
    {
        Assert.True(TabularTextTransformer.TryParse(
            HeaderlessTable,
            out var headers,
            out var rows));

        Assert.Equal(["Column1", "Column2", "Column3", "Column4"], headers);
        Assert.Equal(
            ["d-----", "17.11.2025", "10:44", "ai-chat-gui"],
            rows[0]);
    }

    [Fact]
    public void ConvertsTableToJson()
    {
        Assert.True(TabularTextTransformer.TryConvertToJson(
            PowerShellTable,
            out var json));

        using var document = JsonDocument.Parse(json);
        var firstRow = document.RootElement[0];
        Assert.Equal("ai-chat-gui", firstRow.GetProperty("Name").GetString());
        Assert.Equal("", firstRow.GetProperty("Length").GetString());
    }

    [Fact]
    public void ConvertsTableToXml()
    {
        Assert.True(TabularTextTransformer.TryConvertToXml(
            PowerShellTable,
            out var xml));

        var document = XDocument.Parse(xml);
        var nameField = document
            .Descendants("field")
            .First(field => (string?)field.Attribute("name") == "Name");
        Assert.Equal("ai-chat-gui", nameField.Value);
    }

    [Fact]
    public void ConvertsTableToCsvAndEscapesCells()
    {
        Assert.True(TabularTextTransformer.TryConvertToCsv(
            PowerShellTable,
            out var csv));

        Assert.Contains(
            "-a----,05.02.2026     13:22,1234,\"report,final.txt\"",
            csv);
    }

    [Theory]
    [InlineData("plain text")]
    [InlineData("Name Value\none two")]
    [InlineData("Name Value\n---- -----")]
    public void RejectsTextWithoutDataRows(string value)
    {
        Assert.False(TabularTextTransformer.TryParse(value, out _, out _));
    }
}
