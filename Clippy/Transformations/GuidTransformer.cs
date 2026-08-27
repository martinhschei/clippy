namespace Clippy.Transformations;

public static class GuidTransformer
{
    public static bool TryFormat(
        string value,
        string format,
        bool uppercase,
        out string formattedGuid)
    {
        if (!Guid.TryParse(value, out var guid))
        {
            formattedGuid = string.Empty;
            return false;
        }

        var result = guid.ToString(format);
        formattedGuid = uppercase
            ? result.ToUpperInvariant()
            : result.ToLowerInvariant();
        return true;
    }
}
