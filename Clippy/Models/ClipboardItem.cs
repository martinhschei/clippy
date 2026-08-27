using System.ComponentModel;
using System.Windows.Media.Imaging;

namespace Clippy.Models;

public sealed class ClipboardItem(
    ClipboardContent content,
    string kind,
    string preview,
    BitmapSource? image = null,
    bool canPrettifyJson = false,
    bool canDecodeBase64 = false,
    bool canDecodeUrl = false,
    bool canDecodeHtml = false,
    bool canDecodeJwt = false,
    bool canDecodeUnicode = false,
    bool canDecodeJsonString = false,
    bool canDecodeHex = false,
    bool canTransformText = false,
    bool canTransformXml = false,
    bool canTransformTimestamp = false,
    bool canTransformGuid = false,
    bool canTransformQueryString = false,
    bool canTransformTabularText = false,
    Uri? linkUri = null,
    IReadOnlyList<EmailLink>? emailLinks = null) : INotifyPropertyChanged
{
    private bool _isTransformedText;
    private bool _isSaved;
    private bool _usesScrollablePreview;
    private string _preview = preview;

    public ClipboardContent Content { get; } = content;

    public string? OriginalText { get; private set; } = content.Text;

    public string Kind { get; } = kind;

    public string Preview
    {
        get => _preview;
        set
        {
            if (_preview == value)
            {
                return;
            }

            _preview = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Preview)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CanReset)));
        }
    }

    public BitmapSource? Image { get; } = image;

    public bool HasImage => Image is not null;

    public bool CanPrettifyJson { get; } = canPrettifyJson;

    public bool CanDecodeBase64 =>
        canDecodeBase64 && !IsTransformedText;

    public bool CanDecodeUrl =>
        canDecodeUrl && !IsTransformedText;

    public bool CanDecodeHtml =>
        canDecodeHtml && !IsTransformedText;

    public bool CanDecodeJwt =>
        canDecodeJwt && !IsTransformedText;

    public bool CanDecodeUnicode =>
        canDecodeUnicode && !IsTransformedText;

    public bool CanDecodeJsonString =>
        canDecodeJsonString && !IsTransformedText;

    public bool CanDecodeHex =>
        canDecodeHex && !IsTransformedText;

    public bool CanEncodeText =>
        Content.Kind == ClipboardContentKind.Text &&
        !CanDecodeBase64 &&
        !CanDecodeUrl &&
        !CanDecodeHtml &&
        !CanDecodeJwt &&
        !CanDecodeUnicode &&
        !CanDecodeJsonString &&
        !CanDecodeHex &&
        !CanTransformTimestamp;

    public bool CanTransformText { get; } = canTransformText;

    public bool CanTransformXml { get; } = canTransformXml;

    public bool CanTransformTimestamp { get; } = canTransformTimestamp;

    public bool CanTransformGuid { get; } = canTransformGuid;

    public bool CanTransformQueryString { get; } = canTransformQueryString;

    public bool CanTransformTabularText { get; } = canTransformTabularText;

    public bool CanReset =>
        OriginalText is not null && Preview != OriginalText;

    public bool HasTextContent =>
        OriginalText is not null;

    public Uri? LinkUri { get; } = linkUri;

    public bool IsLink =>
        LinkUri is not null && !IsTransformedText;

    public IReadOnlyList<EmailLink> EmailLinks { get; } =
        emailLinks ?? [];

    public bool HasEmailLinks =>
        EmailLinks.Count > 0;

    public bool IsSaved
    {
        get => _isSaved;
        set
        {
            if (_isSaved == value)
            {
                return;
            }

            _isSaved = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSaved)));
        }
    }

    public bool IsTransformedText
    {
        get => _isTransformedText;
        set
        {
            if (_isTransformedText == value)
            {
                return;
            }

            _isTransformedText = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsTransformedText)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CanDecodeBase64)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CanDecodeUrl)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CanDecodeHtml)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CanDecodeJwt)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CanDecodeUnicode)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CanDecodeJsonString)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CanDecodeHex)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CanEncodeText)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsLink)));
        }
    }

    public bool UsesScrollablePreview
    {
        get => _usesScrollablePreview;
        set
        {
            if (_usesScrollablePreview == value)
            {
                return;
            }

            _usesScrollablePreview = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(UsesScrollablePreview)));
        }
    }

    public DateTime CopiedAt { get; private set; } = DateTime.Now;

    public event PropertyChangedEventHandler? PropertyChanged;

    public void PreserveOriginalText(string? originalText)
    {
        OriginalText = originalText;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(OriginalText)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CanReset)));
    }

    internal void RestorePersistedState(
        string preview,
        string? originalText,
        bool isTransformedText,
        bool usesScrollablePreview,
        DateTime copiedAt)
    {
        Preview = preview;
        PreserveOriginalText(originalText);
        IsTransformedText = isTransformedText;
        UsesScrollablePreview = usesScrollablePreview;
        CopiedAt = copiedAt;
        IsSaved = true;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CopiedAt)));
    }

    public bool Matches(ClipboardContent content)
    {
        if (Content.IsEquivalentTo(content))
        {
            return true;
        }

        return content.Kind == ClipboardContentKind.Text &&
               Preview == content.Text;
    }
}
