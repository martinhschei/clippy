using System.Globalization;
using System.Text.Json;

namespace Clippy.Transformations;

public static class QueryStringTransformer
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public static bool TryParse(
        string value,
        out IReadOnlyList<KeyValuePair<string, string>> parameters)
    {
        var candidate = value.Trim().TrimStart('?');
        var normalizedCandidate = candidate
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n');
        var isPrettyQuery = normalizedCandidate.Contains(" = ", StringComparison.Ordinal);
        var segments = normalizedCandidate.Contains('\n') || isPrettyQuery
            ? normalizedCandidate.Split('\n')
            : normalizedCandidate.Split('&');

        var parsedParameters = new List<KeyValuePair<string, string>>();
        foreach (var segment in segments)
        {
            var prettySeparatorIndex = segment.IndexOf(" = ", StringComparison.Ordinal);
            var separatorIndex = prettySeparatorIndex >= 0
                ? prettySeparatorIndex
                : segment.IndexOf('=');
            var separatorLength = prettySeparatorIndex >= 0 ? 3 : 1;
            if (separatorIndex <= 0)
            {
                parameters = [];
                return false;
            }

            string key;
            string parameterValue;
            try
            {
                key = DecodeComponent(segment[..separatorIndex].Trim());
                parameterValue = DecodeComponent(
                    segment[(separatorIndex + separatorLength)..].Trim());
            }
            catch (UriFormatException)
            {
                parameters = [];
                return false;
            }

            if (key.Length == 0)
            {
                parameters = [];
                return false;
            }

            parsedParameters.Add(new KeyValuePair<string, string>(key, parameterValue));
        }

        parameters = parsedParameters;
        return parsedParameters.Count > 0;
    }

    public static bool TryPrettyPrint(string value, out string prettyQuery)
    {
        if (!TryParse(value, out var parameters))
        {
            prettyQuery = string.Empty;
            return false;
        }

        prettyQuery = string.Join(
            Environment.NewLine,
            parameters.Select(parameter =>
                $"{EncodePrettyComponent(parameter.Key)} = " +
                EncodePrettyComponent(parameter.Value)));
        return true;
    }

    public static bool TryBuild(string value, out string queryString)
    {
        if (!TryParse(value, out var parameters))
        {
            queryString = string.Empty;
            return false;
        }

        queryString = BuildParameters(parameters);
        return true;
    }

    public static bool TryBuildFromJson(string value, out string queryString)
    {
        try
        {
            using var document = JsonDocument.Parse(value);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                queryString = string.Empty;
                return false;
            }

            var parameters = new List<KeyValuePair<string, string>>();
            foreach (var property in document.RootElement.EnumerateObject())
            {
                if (property.Value.ValueKind == JsonValueKind.Array)
                {
                    foreach (var arrayValue in property.Value.EnumerateArray())
                    {
                        parameters.Add(new KeyValuePair<string, string>(
                            property.Name,
                            ConvertJsonValue(arrayValue)));
                    }
                }
                else
                {
                    parameters.Add(new KeyValuePair<string, string>(
                        property.Name,
                        ConvertJsonValue(property.Value)));
                }
            }

            queryString = BuildParameters(parameters);
            return true;
        }
        catch (JsonException)
        {
            queryString = string.Empty;
            return false;
        }
    }

    public static bool TryConvertToJson(string value, out string json)
    {
        if (!TryParse(value, out var parameters))
        {
            json = string.Empty;
            return false;
        }

        var result = new Dictionary<string, object?>();
        foreach (var group in parameters.GroupBy(parameter => parameter.Key))
        {
            var values = group
                .Select(parameter => InferJsonValue(parameter.Value))
                .ToArray();
            result[group.Key] = values.Length == 1 ? values[0] : values;
        }

        json = JsonSerializer.Serialize(result, JsonOptions);
        return true;
    }

    private static string DecodeComponent(string value) =>
        Uri.UnescapeDataString(value.Replace("+", " ", StringComparison.Ordinal));

    private static string EncodePrettyComponent(string value) =>
        value.Replace("%", "%25", StringComparison.Ordinal)
            .Replace("=", "%3D", StringComparison.Ordinal)
            .Replace("\r", "%0D", StringComparison.Ordinal)
            .Replace("\n", "%0A", StringComparison.Ordinal);

    private static string BuildParameters(
        IEnumerable<KeyValuePair<string, string>> parameters) =>
        string.Join(
            "&",
            parameters.Select(parameter =>
                $"{Uri.EscapeDataString(parameter.Key)}=" +
                Uri.EscapeDataString(parameter.Value)));

    private static string ConvertJsonValue(JsonElement value) =>
        value.ValueKind switch
        {
            JsonValueKind.String => value.GetString() ?? string.Empty,
            JsonValueKind.Null => string.Empty,
            JsonValueKind.True => bool.TrueString.ToLowerInvariant(),
            JsonValueKind.False => bool.FalseString.ToLowerInvariant(),
            _ => value.GetRawText()
        };

    private static object? InferJsonValue(string value)
    {
        if (string.Equals(value, "null", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (bool.TryParse(value, out var booleanValue))
        {
            return booleanValue;
        }

        if (long.TryParse(
                value,
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out var integerValue) &&
            integerValue.ToString(CultureInfo.InvariantCulture) == value)
        {
            return integerValue;
        }

        if (decimal.TryParse(
                value,
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out var decimalValue) &&
            decimalValue.ToString(CultureInfo.InvariantCulture) == value)
        {
            return decimalValue;
        }

        return value;
    }
}
