using System.Net;
using System.Text;
using System.Text.Json;

namespace Clippy.Transformations;

public static class EncodingTransformer
{
    public static string ToBase64(string value) =>
        Convert.ToBase64String(Encoding.UTF8.GetBytes(value));

    public static string ToUrlEncoded(string value) =>
        Uri.EscapeDataString(value);

    public static string ToHtmlEncoded(string value) =>
        WebUtility.HtmlEncode(value);

    public static string ToUnicodeEscaped(string value) =>
        TextTransformer.EscapeUnicode(value);

    public static string ToJsonString(string value) =>
        JsonSerializer.Serialize(value);

    public static string ToHex(string value) =>
        Convert.ToHexString(Encoding.UTF8.GetBytes(value));
}
