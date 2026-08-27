using System.IO;
using System.Xml;
using System.Xml.Linq;
using Clippy.Models;

namespace Clippy.Detectors;

public sealed class XmlDetector : IClipboardDetector
{
    public ClipboardItem? Detect(ClipboardContent content)
    {
        if (content.Kind != ClipboardContentKind.Text ||
            content.Text is null ||
            !TryParse(content.Text, out _))
        {
            return null;
        }

        return new ClipboardItem(
            content,
            "XML",
            content.Text,
            canTransformXml: true);
    }

    public static bool TryPrettify(string value, out string prettifiedXml)
    {
        if (TryParse(value, out var document))
        {
            prettifiedXml = Serialize(document, SaveOptions.None);
            return true;
        }

        prettifiedXml = string.Empty;
        return false;
    }

    public static bool TryMinify(string value, out string minifiedXml)
    {
        if (TryParse(value, out var document))
        {
            minifiedXml = Serialize(document, SaveOptions.DisableFormatting);
            return true;
        }

        minifiedXml = string.Empty;
        return false;
    }

    private static bool TryParse(string value, out XDocument document)
    {
        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            IgnoreWhitespace = true,
            XmlResolver = null
        };

        try
        {
            using var stringReader = new StringReader(value);
            using var xmlReader = XmlReader.Create(stringReader, settings);
            document = XDocument.Load(xmlReader, LoadOptions.None);
            return document.Root is not null;
        }
        catch (XmlException)
        {
            document = new XDocument();
            return false;
        }
    }

    private static string Serialize(XDocument document, SaveOptions options)
    {
        var content = document.ToString(options);
        return document.Declaration is null
            ? content
            : document.Declaration + (
                options == SaveOptions.DisableFormatting
                    ? string.Empty
                    : Environment.NewLine) + content;
    }
}
