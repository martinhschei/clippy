using System.Text;
using System.Text.RegularExpressions;

namespace Clippy.Transformations;

public static partial class TextTransformer
{
    public static string ToCamelCase(string value)
    {
        var words = GetWords(value);
        if (words.Count == 0)
        {
            return value;
        }

        var result = new StringBuilder(words[0].ToLowerInvariant());
        foreach (var word in words.Skip(1))
        {
            AppendCapitalized(result, word);
        }

        return result.ToString();
    }

    public static string ToPascalCase(string value)
    {
        var words = GetWords(value);
        if (words.Count == 0)
        {
            return value;
        }

        var result = new StringBuilder();
        foreach (var word in words)
        {
            AppendCapitalized(result, word);
        }

        return result.ToString();
    }

    public static string ToSnakeCase(string value) =>
        JoinWords(value, "_");

    public static string ToKebabCase(string value) =>
        JoinWords(value, "-");

    public static string SortLines(string value)
    {
        var (lines, lineEnding, hasTrailingLineEnding) = GetLines(value);
        return JoinTransformedLines(
            lines.OrderBy(line => line, StringComparer.OrdinalIgnoreCase)
                .ThenBy(line => line, StringComparer.Ordinal),
            lineEnding,
            hasTrailingLineEnding);
    }

    public static string RemoveDuplicateLines(string value)
    {
        var (lines, lineEnding, hasTrailingLineEnding) = GetLines(value);
        return JoinTransformedLines(
            lines.Distinct(StringComparer.Ordinal),
            lineEnding,
            hasTrailingLineEnding);
    }

    public static string SortUniqueLines(string value)
    {
        var (lines, lineEnding, hasTrailingLineEnding) = GetLines(value);
        return JoinTransformedLines(
            lines.Distinct(StringComparer.Ordinal)
                .OrderBy(line => line, StringComparer.OrdinalIgnoreCase)
                .ThenBy(line => line, StringComparer.Ordinal),
            lineEnding,
            hasTrailingLineEnding);
    }

    public static string RemoveEmptyLines(string value)
    {
        var (lines, lineEnding, hasTrailingLineEnding) = GetLines(value);
        var nonEmptyLines = lines
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .ToArray();
        if (nonEmptyLines.Length == 0)
        {
            return string.Empty;
        }

        return JoinTransformedLines(
            nonEmptyLines,
            lineEnding,
            hasTrailingLineEnding);
    }

    public static string JoinLines(string value)
    {
        var (lines, _, _) = GetLines(value);
        return string.Join(
            " ",
            lines.Select(line => line.Trim())
                .Where(line => line.Length > 0));
    }

    public static string RemoveLineBreaks(string value) =>
        NormalizeLineEndings(value, string.Empty);

    public static string NormalizeLineEndings(string value, string lineEnding) =>
        value.Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n')
            .Replace("\n", lineEnding, StringComparison.Ordinal);

    public static string NormalizeWhitespace(string value) =>
        WhitespacePattern().Replace(value, " ").Trim();

    public static string EscapeUnicode(string value)
    {
        var result = new StringBuilder(value.Length * 6);
        foreach (var character in value)
        {
            result.Append(@"\u");
            result.Append(((int)character).ToString("X4"));
        }

        return result.ToString();
    }

    private static IReadOnlyList<string> GetWords(string value) =>
        WordPattern()
            .Matches(value)
            .Cast<Match>()
            .Select(match => match.Value)
            .ToArray();

    private static string JoinWords(string value, string separator)
    {
        var words = GetWords(value);
        return words.Count == 0
            ? value
            : string.Join(separator, words.Select(word => word.ToLowerInvariant()));
    }

    private static void AppendCapitalized(StringBuilder result, string word)
    {
        var normalizedWord = word.ToLowerInvariant();
        result.Append(char.ToUpperInvariant(normalizedWord[0]));
        result.Append(normalizedWord.AsSpan(1));
    }

    private static string JoinTransformedLines(
        IEnumerable<string> lines,
        string lineEnding,
        bool hasTrailingLineEnding)
    {
        var result = string.Join(lineEnding, lines);
        return hasTrailingLineEnding ? result + lineEnding : result;
    }

    private static (string[] Lines, string LineEnding, bool HasTrailingLineEnding) GetLines(
        string value)
    {
        var lineEnding = value.Contains("\r\n", StringComparison.Ordinal)
            ? "\r\n"
            : value.Contains('\r')
                ? "\r"
                : "\n";

        var normalizedValue = value
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n');
        var hasTrailingLineEnding = normalizedValue.EndsWith('\n');
        var lines = normalizedValue.Split('\n');
        if (hasTrailingLineEnding)
        {
            lines = lines[..^1];
        }

        return (lines, lineEnding, hasTrailingLineEnding);
    }

    [GeneratedRegex(
        @"[\p{Lu}]+(?=[\p{Lu}][\p{Ll}\p{Lt}]|\d|\b)|" +
        @"[\p{Lu}\p{Lt}]?[\p{Ll}\p{Lm}\p{Lo}\p{Mn}\p{Mc}]+|" +
        @"[\p{Lu}\p{Lt}]+|\d+")]
    private static partial Regex WordPattern();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespacePattern();
}
