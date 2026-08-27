using System.Text;
using System.Text.Json;
using System.Xml.Linq;

namespace Clippy.Transformations;

public static class TabularTextTransformer
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public static bool TryParse(
        string value,
        out IReadOnlyList<string> headers,
        out IReadOnlyList<IReadOnlyList<string>> rows)
    {
        var lines = value
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n')
            .Split('\n')
            .SkipWhile(string.IsNullOrWhiteSpace)
            .Reverse()
            .SkipWhile(string.IsNullOrWhiteSpace)
            .Reverse()
            .ToArray();

        if (lines.Length < 2)
        {
            headers = [];
            rows = [];
            return false;
        }

        var separatorIndex = Array.FindIndex(lines, IsSeparatorLine);
        if (separatorIndex == 1 &&
            TryParseTableWithHeader(lines, out headers, out rows))
        {
            return true;
        }

        return TryParseHeaderlessTable(lines, out headers, out rows);
    }

    private static bool TryParseTableWithHeader(
        IReadOnlyList<string> lines,
        out IReadOnlyList<string> headers,
        out IReadOnlyList<IReadOnlyList<string>> rows)
    {
        if (!TryGetColumnBoundaries(
                lines,
                lines[1],
                out var columnBoundaries))
        {
            headers = [];
            rows = [];
            return false;
        }

        var parsedHeaders = ParseLine(lines[0], columnBoundaries);
        if (parsedHeaders.Any(string.IsNullOrWhiteSpace) ||
            parsedHeaders.Distinct(StringComparer.OrdinalIgnoreCase).Count() !=
            parsedHeaders.Count)
        {
            headers = [];
            rows = [];
            return false;
        }

        var parsedRows = new List<IReadOnlyList<string>>();
        foreach (var line in lines.Skip(2))
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var parsedRow = ParseLine(line, columnBoundaries);
            if (parsedRow.All(string.IsNullOrEmpty))
            {
                headers = [];
                rows = [];
                return false;
            }

            parsedRows.Add(parsedRow);
        }

        headers = parsedHeaders;
        rows = parsedRows;
        return parsedRows.Count > 0;
    }

    private static bool TryParseHeaderlessTable(
        IReadOnlyList<string> lines,
        out IReadOnlyList<string> headers,
        out IReadOnlyList<IReadOnlyList<string>> rows)
    {
        if (lines.Count < 3 ||
            !TryGetSharedWhitespaceBoundaries(lines, out var columnBoundaries) ||
            columnBoundaries.Count < 2)
        {
            headers = [];
            rows = [];
            return false;
        }

        var parsedRows = lines
            .Select(line => ParseLine(line, columnBoundaries))
            .ToArray();
        if (parsedRows.Any(row => row.Any(string.IsNullOrWhiteSpace)))
        {
            headers = [];
            rows = [];
            return false;
        }

        headers = Enumerable
            .Range(1, columnBoundaries.Count + 1)
            .Select(index => $"Column{index}")
            .ToArray();
        rows = parsedRows;
        return true;
    }

    public static bool TryConvertToJson(string value, out string json)
    {
        if (!TryParse(value, out var headers, out var rows))
        {
            json = string.Empty;
            return false;
        }

        var records = rows.Select(row =>
            headers
                .Select((header, index) =>
                    new KeyValuePair<string, string>(header, row[index]))
                .ToDictionary(pair => pair.Key, pair => pair.Value));

        json = JsonSerializer.Serialize(records, JsonOptions);
        return true;
    }

    public static bool TryConvertToXml(string value, out string xml)
    {
        if (!TryParse(value, out var headers, out var rows))
        {
            xml = string.Empty;
            return false;
        }

        var document = new XDocument(
            new XElement(
                "table",
                rows.Select(row =>
                    new XElement(
                        "row",
                        headers.Select((header, index) =>
                            new XElement(
                                "field",
                                new XAttribute("name", header),
                                row[index]))))));

        xml = document.ToString();
        return true;
    }

    public static bool TryConvertToCsv(string value, out string csv)
    {
        if (!TryParse(value, out var headers, out var rows))
        {
            csv = string.Empty;
            return false;
        }

        var output = new StringBuilder();
        AppendCsvRow(output, headers);
        foreach (var row in rows)
        {
            output.AppendLine();
            AppendCsvRow(output, row);
        }

        csv = output.ToString();
        return true;
    }

    private static bool IsSeparatorLine(string line)
    {
        var groups = line.Split(
            [' ', '\t'],
            StringSplitOptions.RemoveEmptyEntries);
        return groups.Length >= 2 &&
               groups.All(group =>
                   group.Length >= 2 && group.All(character => character == '-'));
    }

    private static bool TryGetColumnBoundaries(
        IReadOnlyList<string> lines,
        string separatorLine,
        out IReadOnlyList<int> columnBoundaries)
    {
        var groups = new List<(int Start, int End)>();
        var inColumn = false;
        var columnStart = 0;

        for (var index = 0; index < separatorLine.Length; index++)
        {
            if (separatorLine[index] == '-' && !inColumn)
            {
                columnStart = index;
                inColumn = true;
            }
            else if (separatorLine[index] != '-')
            {
                if (inColumn)
                {
                    groups.Add((columnStart, index - 1));
                }

                inColumn = false;
            }
        }

        if (inColumn)
        {
            groups.Add((columnStart, separatorLine.Length - 1));
        }

        if (groups.Count < 2)
        {
            columnBoundaries = [];
            return false;
        }

        var boundaries = new List<int>();
        for (var index = 0; index < groups.Count - 1; index++)
        {
            var gapStart = groups[index].End + 1;
            var gapEnd = groups[index + 1].Start - 1;
            var sharedWhitespace = Enumerable
                .Range(gapStart, gapEnd - gapStart + 1)
                .Where(position => lines.All(line =>
                    position >= line.Length || char.IsWhiteSpace(line[position])))
                .ToArray();

            if (sharedWhitespace.Length == 0)
            {
                columnBoundaries = [];
                return false;
            }

            boundaries.Add(
                sharedWhitespace[sharedWhitespace.Length / 2]);
        }

        columnBoundaries = boundaries;
        return true;
    }

    private static bool TryGetSharedWhitespaceBoundaries(
        IReadOnlyList<string> lines,
        out IReadOnlyList<int> columnBoundaries)
    {
        var maximumLength = lines.Max(line => line.Length);
        var boundaries = new List<int>();
        var runStart = -1;

        for (var position = 0; position <= maximumLength; position++)
        {
            var isSharedWhitespace =
                position < maximumLength &&
                lines.All(line =>
                    position >= line.Length || char.IsWhiteSpace(line[position]));

            if (isSharedWhitespace && runStart < 0)
            {
                runStart = position;
            }
            else if (!isSharedWhitespace && runStart >= 0)
            {
                var runLength = position - runStart;
                var hasContentBefore = lines.Any(line =>
                    line.Take(runStart).Any(character => !char.IsWhiteSpace(character)));
                var hasContentAfter = lines.Any(line =>
                    line.Skip(position).Any(character => !char.IsWhiteSpace(character)));

                if (runLength >= 2 && hasContentBefore && hasContentAfter)
                {
                    boundaries.Add(runStart + (runLength / 2));
                }

                runStart = -1;
            }
        }

        columnBoundaries = boundaries;
        return boundaries.Count > 0;
    }

    private static IReadOnlyList<string> ParseLine(
        string line,
        IReadOnlyList<int> columnBoundaries)
    {
        var cells = new string[columnBoundaries.Count + 1];
        var start = 0;
        for (var index = 0; index < cells.Length; index++)
        {
            if (start >= line.Length)
            {
                cells[index] = string.Empty;
                continue;
            }

            var end = index < columnBoundaries.Count
                ? Math.Min(columnBoundaries[index], line.Length)
                : line.Length;
            cells[index] = line[start..end].Trim();
            start = end;
        }

        return cells;
    }

    private static void AppendCsvRow(
        StringBuilder output,
        IEnumerable<string> cells)
    {
        output.AppendJoin(",", cells.Select(EscapeCsvCell));
    }

    private static string EscapeCsvCell(string value)
    {
        if (!value.Contains(',') &&
            !value.Contains('"') &&
            !value.Contains('\r') &&
            !value.Contains('\n'))
        {
            return value;
        }

        return $"\"{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
    }
}
