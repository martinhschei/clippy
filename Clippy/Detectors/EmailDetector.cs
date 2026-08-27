using System.Net.Mail;
using System.Text.RegularExpressions;
using Clippy.Models;

namespace Clippy.Detectors;

public sealed partial class EmailDetector : IClipboardDetector
{
    public ClipboardItem? Detect(ClipboardContent content)
    {
        if (content.Kind != ClipboardContentKind.Text || content.Text is null)
        {
            return null;
        }

        var candidate = content.Text.Trim();
        if (TryParseEmail(candidate, out var emailAddress))
        {
            var mailtoUri = CreateMailtoUri(emailAddress.Address);
            return mailtoUri is null
                ? null
                : new ClipboardItem(
                    content,
                    "Email",
                    emailAddress.Address,
                    linkUri: mailtoUri);
        }

        var emailLinks = EmailPattern()
            .Matches(content.Text)
            .Select(match => match.Value)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(CreateEmailLink)
            .Where(link => link is not null)
            .Cast<EmailLink>()
            .ToArray();

        if (emailLinks.Length == 0)
        {
            return null;
        }

        return new ClipboardItem(
            content,
            "Text with Email",
            content.Text,
            emailLinks: emailLinks);
    }

    private static bool TryParseEmail(string value, out MailAddress emailAddress) =>
        MailAddress.TryCreate(value, out emailAddress!) &&
        string.Equals(value, emailAddress.Address, StringComparison.OrdinalIgnoreCase);

    private static Uri? CreateMailtoUri(string address) =>
        Uri.TryCreate($"mailto:{address}", UriKind.Absolute, out var mailtoUri)
            ? mailtoUri
            : null;

    private static EmailLink? CreateEmailLink(string address)
    {
        if (!TryParseEmail(address, out var parsedAddress) ||
            CreateMailtoUri(parsedAddress.Address) is not { } mailtoUri)
        {
            return null;
        }

        return new EmailLink(parsedAddress.Address, mailtoUri);
    }

    [GeneratedRegex(
        @"[A-Z0-9.!#$%&'*+/=?^_`{|}~-]+@[A-Z0-9-]+(?:\.[A-Z0-9-]+)+",
        RegexOptions.IgnoreCase)]
    private static partial Regex EmailPattern();
}
