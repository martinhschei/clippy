using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Navigation;
using Clippy.Detectors;
using Clippy.Models;
using Clippy.Services;
using Clippy.Transformations;

namespace Clippy;

public partial class MainWindow : Window
{
    private const int WmClipboardUpdate = 0x031D;
    private readonly ClipboardDetectorPipeline _detectorPipeline =
        ClipboardDetectorPipeline.CreateDefault();
    private readonly SecureClipboardStorage _secureStorage = new();
    private bool _isLoadingSavedItems;
    private bool _isPersistingSavedItems;
    private HwndSource? _windowSource;

    public ObservableCollection<ClipboardItem> ClipboardItems { get; } = [];

    public MainWindow()
    {
        InitializeComponent();
        DataContext = this;
        ClipboardItems.CollectionChanged += ClipboardItems_CollectionChanged;
        LoadSavedItems();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        var windowHandle = new WindowInteropHelper(this).Handle;
        _windowSource = HwndSource.FromHwnd(windowHandle);
        _windowSource.AddHook(WindowMessageHook);

        if (!AddClipboardFormatListener(windowHandle))
        {
            throw new Win32Exception(
                Marshal.GetLastWin32Error(),
                "Clippy could not start monitoring the clipboard.");
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        if (_windowSource is not null)
        {
            RemoveClipboardFormatListener(_windowSource.Handle);
            _windowSource.RemoveHook(WindowMessageHook);
        }

        base.OnClosed(e);
    }

    private IntPtr WindowMessageHook(
        IntPtr hwnd,
        int message,
        IntPtr wParam,
        IntPtr lParam,
        ref bool handled)
    {
        if (message == WmClipboardUpdate)
        {
            _ = CaptureClipboardAsync();
        }

        return IntPtr.Zero;
    }

    private async Task CaptureClipboardAsync()
    {
        const int maximumAttempts = 4;

        for (var attempt = 1; attempt <= maximumAttempts; attempt++)
        {
            try
            {
                var content = ReadClipboardContent();
                var item = content is null ? null : _detectorPipeline.Detect(content);
                if (item is not null && content is not null)
                {
                    var existingItem = ClipboardItems.FirstOrDefault(
                        clipboardItem => clipboardItem.Matches(content));
                    var existingIndex = existingItem is null
                        ? -1
                        : ClipboardItems.IndexOf(existingItem);

                    if (existingIndex > 0)
                    {
                        if (existingItem!.Kind == item.Kind)
                        {
                            ClipboardItems.Move(existingIndex, 0);
                        }
                        else
                        {
                            item.IsSaved = existingItem.IsSaved;
                            ClipboardItems.RemoveAt(existingIndex);
                            ClipboardItems.Insert(0, item);
                        }
                    }
                    else if (existingIndex == 0)
                    {
                        if (ClipboardItems[0].Kind != item.Kind)
                        {
                            item.IsSaved = ClipboardItems[0].IsSaved;
                            ClipboardItems[0] = item;
                        }
                    }
                    else
                    {
                        ClipboardItems.Insert(0, item);
                    }
                }

                return;
            }
            catch (ExternalException) when (attempt < maximumAttempts)
            {
                await Task.Delay(40 * attempt);
            }
            catch (ExternalException exception)
            {
                Debug.WriteLine($"Unable to read the clipboard: {exception}");
                return;
            }
        }
    }

    private static ClipboardContent? ReadClipboardContent()
    {
        if (Clipboard.ContainsFileDropList())
        {
            var files = Clipboard.GetFileDropList().Cast<string>().ToArray();
            return files.Length == 0
                ? null
                : ClipboardContent.FromFiles(files);
        }

        if (Clipboard.ContainsImage())
        {
            var image = Clipboard.GetImage();
            image?.Freeze();
            return image is null
                ? null
                : ClipboardContent.FromImage(image);
        }

        if (Clipboard.ContainsText())
        {
            var text = Clipboard.GetText();
            if (string.IsNullOrEmpty(text))
            {
                return null;
            }

            return ClipboardContent.FromText(text);
        }

        return null;
    }

    private void PrettifyJsonMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetMenuItemClipboardItem(sender, out var item) ||
            !JsonDetector.TryPrettify(item.Preview, out var prettifiedJson))
        {
            return;
        }

        item.Preview = prettifiedJson;
        item.IsTransformedText = true;
        item.UsesScrollablePreview = true;
    }

    private void MinifyJsonMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetMenuItemClipboardItem(sender, out var item) ||
            !JsonDetector.TryMinify(item.Preview, out var minifiedJson))
        {
            return;
        }

        item.Preview = minifiedJson;
        item.IsTransformedText = true;
        item.UsesScrollablePreview = true;
    }

    private void JsonToQueryMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (TryGetMenuItemClipboardItem(sender, out var item) &&
            QueryStringTransformer.TryBuildFromJson(item.Preview, out var queryString))
        {
            ReplaceWithDetectedText(item, queryString);
        }
    }

    private void PrettifyXmlMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetMenuItemClipboardItem(sender, out var item) ||
            !XmlDetector.TryPrettify(item.Preview, out var prettifiedXml))
        {
            return;
        }

        item.Preview = prettifiedXml;
        item.IsTransformedText = true;
        item.UsesScrollablePreview = true;
    }

    private void MinifyXmlMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetMenuItemClipboardItem(sender, out var item) ||
            !XmlDetector.TryMinify(item.Preview, out var minifiedXml))
        {
            return;
        }

        item.Preview = minifiedXml;
        item.IsTransformedText = true;
        item.UsesScrollablePreview = true;
    }

    private void TabularTextToJsonMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (TryGetMenuItemClipboardItem(sender, out var item) &&
            TabularTextTransformer.TryConvertToJson(item.Preview, out var json))
        {
            ReplaceWithDetectedText(item, json);
        }
    }

    private void TabularTextToXmlMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (TryGetMenuItemClipboardItem(sender, out var item) &&
            TabularTextTransformer.TryConvertToXml(item.Preview, out var xml))
        {
            ReplaceWithDetectedText(item, xml);
        }
    }

    private void TabularTextToCsvMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (TryGetMenuItemClipboardItem(sender, out var item) &&
            TabularTextTransformer.TryConvertToCsv(item.Preview, out var csv))
        {
            ReplaceWithDetectedText(item, csv);
        }
    }

    private void DecodeJwtHeaderMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (TryGetMenuItemClipboardItem(sender, out var item) &&
            JwtDetector.TryDecode(item.Preview, out var header, out _))
        {
            ReplaceWithDetectedText(item, header);
        }
    }

    private void DecodeJwtPayloadMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (TryGetMenuItemClipboardItem(sender, out var item) &&
            JwtDetector.TryDecode(item.Preview, out _, out var payload))
        {
            ReplaceWithDetectedText(item, payload);
        }
    }

    private void DecodeJwtAllMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (TryGetMenuItemClipboardItem(sender, out var item) &&
            JwtDetector.TryDecode(item.Preview, out var header, out var payload))
        {
            ReplaceWithDetectedText(
                item,
                $"Header:{Environment.NewLine}{header}{Environment.NewLine}{Environment.NewLine}" +
                $"Payload:{Environment.NewLine}{payload}");
        }
    }

    private void TimestampUtcMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (TryGetTimestamp(sender, out var item, out var timestamp))
        {
            ReplaceWithDetectedText(
                item,
                TimestampTransformer.ToUtcIso8601(timestamp));
        }
    }

    private void TimestampLocalMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (TryGetTimestamp(sender, out var item, out var timestamp))
        {
            ReplaceWithDetectedText(
                item,
                TimestampTransformer.ToLocalTime(timestamp));
        }
    }

    private void TimestampUnixSecondsMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (TryGetTimestamp(sender, out var item, out var timestamp))
        {
            ReplaceWithDetectedText(
                item,
                TimestampTransformer.ToUnixSeconds(timestamp));
        }
    }

    private void TimestampUnixMillisecondsMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (TryGetTimestamp(sender, out var item, out var timestamp))
        {
            ReplaceWithDetectedText(
                item,
                TimestampTransformer.ToUnixMilliseconds(timestamp));
        }
    }

    private void TimestampTicksMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (TryGetTimestamp(sender, out var item, out var timestamp))
        {
            ReplaceWithDetectedText(
                item,
                TimestampTransformer.ToTicks(timestamp));
        }
    }

    private static bool TryGetTimestamp(
        object sender,
        out ClipboardItem item,
        out DateTimeOffset timestamp)
    {
        if (TryGetMenuItemClipboardItem(sender, out item) &&
            TimestampDetector.TryParse(item.Preview, out timestamp))
        {
            return true;
        }

        timestamp = default;
        return false;
    }

    private void GuidHyphenatedMenuItem_Click(object sender, RoutedEventArgs e) =>
        TransformGuid(sender, "D", uppercase: false);

    private void GuidNoHyphensMenuItem_Click(object sender, RoutedEventArgs e) =>
        TransformGuid(sender, "N", uppercase: false);

    private void GuidBracesMenuItem_Click(object sender, RoutedEventArgs e) =>
        TransformGuid(sender, "B", uppercase: false);

    private void GuidUppercaseMenuItem_Click(object sender, RoutedEventArgs e) =>
        TransformGuid(sender, "D", uppercase: true);

    private void TransformGuid(object sender, string format, bool uppercase)
    {
        if (!TryGetMenuItemClipboardItem(sender, out var item) ||
            !GuidTransformer.TryFormat(
                item.Preview,
                format,
                uppercase,
                out var formattedGuid))
        {
            return;
        }

        ReplaceWithDetectedText(item, formattedGuid);
    }

    private void QueryPrettyMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (TryGetMenuItemClipboardItem(sender, out var item) &&
            QueryStringTransformer.TryPrettyPrint(item.Preview, out var prettyQuery))
        {
            ReplaceWithDetectedText(item, prettyQuery);
        }
    }

    private void QueryCompactMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (TryGetMenuItemClipboardItem(sender, out var item) &&
            QueryStringTransformer.TryBuild(item.Preview, out var compactQuery))
        {
            ReplaceWithDetectedText(item, compactQuery);
        }
    }

    private void QueryToJsonMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (TryGetMenuItemClipboardItem(sender, out var item) &&
            QueryStringTransformer.TryConvertToJson(item.Preview, out var json))
        {
            ReplaceWithDetectedText(item, json);
        }
    }

    private void DecodeBase64_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: ClipboardItem item } ||
            !Base64Detector.TryDecode(item.Preview, out var decodedText))
        {
            return;
        }

        ReplaceWithDetectedText(item, decodedText);
    }

    private void DecodeUrl_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: ClipboardItem item } ||
            !UrlEncodedDetector.TryDecode(item.Preview, out var decodedText))
        {
            return;
        }

        ReplaceWithDetectedText(item, decodedText);
    }

    private void DecodeHtml_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: ClipboardItem item } ||
            !HtmlEncodedDetector.TryDecode(item.Preview, out var decodedText))
        {
            return;
        }

        ReplaceWithDetectedText(item, decodedText);
    }

    private void DecodeUnicode_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: ClipboardItem item } ||
            !UnicodeEscapedDetector.TryDecode(item.Preview, out var decodedText))
        {
            return;
        }

        ReplaceWithDetectedText(item, decodedText);
    }

    private void DecodeJsonString_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: ClipboardItem item } ||
            !JsonStringEncodedDetector.TryDecode(item.Preview, out var decodedText))
        {
            return;
        }

        ReplaceWithDetectedText(item, decodedText);
    }

    private void DecodeHex_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: ClipboardItem item } ||
            !HexDetector.TryDecode(item.Preview, out var decodedText))
        {
            return;
        }

        ReplaceWithDetectedText(item, decodedText);
    }

    private void ResetItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button
            {
                Tag: ClipboardItem { OriginalText: not null } item
            })
        {
            ReplaceWithDetectedText(item, item.OriginalText);
        }
    }

    private void OpenDropdownMenu_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { ContextMenu: not null } button)
        {
            button.ContextMenu.PlacementTarget = button;
            button.ContextMenu.IsOpen = true;
        }
    }

    private void OpenEmailMenu_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button
            {
                Tag: ClipboardItem item,
                ContextMenu: not null
            } button)
        {
            return;
        }

        button.ContextMenu.Items.Clear();
        foreach (var emailLink in item.EmailLinks)
        {
            var menuItem = new MenuItem
            {
                Header = emailLink.Address,
                Tag = emailLink
            };
            menuItem.Click += EmailMenuItem_Click;
            button.ContextMenu.Items.Add(menuItem);
        }

        button.ContextMenu.PlacementTarget = button;
        button.ContextMenu.IsOpen = true;
    }

    private void EmailMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { Tag: EmailLink emailLink })
        {
            OpenLink(emailLink.Uri);
        }
    }

    private void EncodeBase64MenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (TryGetMenuItemClipboardItem(sender, out var item))
        {
            ReplaceWithDetectedText(item, EncodingTransformer.ToBase64(item.Preview));
        }
    }

    private void EncodeUrlMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (TryGetMenuItemClipboardItem(sender, out var item))
        {
            ReplaceWithDetectedText(item, EncodingTransformer.ToUrlEncoded(item.Preview));
        }
    }

    private void EncodeHtmlMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (TryGetMenuItemClipboardItem(sender, out var item))
        {
            ReplaceWithDetectedText(item, EncodingTransformer.ToHtmlEncoded(item.Preview));
        }
    }

    private void EncodeUnicodeMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (TryGetMenuItemClipboardItem(sender, out var item))
        {
            ReplaceWithDetectedText(item, EncodingTransformer.ToUnicodeEscaped(item.Preview));
        }
    }

    private void EncodeJsonStringMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (TryGetMenuItemClipboardItem(sender, out var item))
        {
            ReplaceWithDetectedText(item, EncodingTransformer.ToJsonString(item.Preview));
        }
    }

    private void EncodeHexMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (TryGetMenuItemClipboardItem(sender, out var item))
        {
            ReplaceWithDetectedText(
                item,
                EncodingTransformer.ToHex(item.Preview));
        }
    }

    private void UppercaseMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (TryGetMenuItemClipboardItem(sender, out var item))
        {
            ReplaceWithDetectedText(item, item.Preview.ToUpperInvariant());
        }
    }

    private void TrimMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (TryGetMenuItemClipboardItem(sender, out var item))
        {
            ReplaceWithDetectedText(item, item.Preview.Trim());
        }
    }

    private void LowercaseMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (TryGetMenuItemClipboardItem(sender, out var item))
        {
            ReplaceWithDetectedText(item, item.Preview.ToLowerInvariant());
        }
    }

    private void CamelCaseMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (TryGetMenuItemClipboardItem(sender, out var item))
        {
            ReplaceWithDetectedText(item, TextTransformer.ToCamelCase(item.Preview));
        }
    }

    private void PascalCaseMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (TryGetMenuItemClipboardItem(sender, out var item))
        {
            ReplaceWithDetectedText(item, TextTransformer.ToPascalCase(item.Preview));
        }
    }

    private void SnakeCaseMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (TryGetMenuItemClipboardItem(sender, out var item))
        {
            ReplaceWithDetectedText(item, TextTransformer.ToSnakeCase(item.Preview));
        }
    }

    private void KebabCaseMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (TryGetMenuItemClipboardItem(sender, out var item))
        {
            ReplaceWithDetectedText(item, TextTransformer.ToKebabCase(item.Preview));
        }
    }

    private void SortLinesMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (TryGetMenuItemClipboardItem(sender, out var item))
        {
            ReplaceWithDetectedText(item, TextTransformer.SortLines(item.Preview));
        }
    }

    private void RemoveDuplicateLinesMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (TryGetMenuItemClipboardItem(sender, out var item))
        {
            ReplaceWithDetectedText(item, TextTransformer.RemoveDuplicateLines(item.Preview));
        }
    }

    private void SortUniqueLinesMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (TryGetMenuItemClipboardItem(sender, out var item))
        {
            ReplaceWithDetectedText(item, TextTransformer.SortUniqueLines(item.Preview));
        }
    }

    private void RemoveEmptyLinesMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (TryGetMenuItemClipboardItem(sender, out var item))
        {
            ReplaceWithDetectedText(item, TextTransformer.RemoveEmptyLines(item.Preview));
        }
    }

    private void JoinLinesMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (TryGetMenuItemClipboardItem(sender, out var item))
        {
            ReplaceWithDetectedText(item, TextTransformer.JoinLines(item.Preview));
        }
    }

    private void RemoveLineBreaksMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (TryGetMenuItemClipboardItem(sender, out var item))
        {
            ReplaceWithDetectedText(item, TextTransformer.RemoveLineBreaks(item.Preview));
        }
    }

    private void NormalizeCrLfMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (TryGetMenuItemClipboardItem(sender, out var item))
        {
            ReplaceWithDetectedText(item, TextTransformer.NormalizeLineEndings(item.Preview, "\r\n"));
        }
    }

    private void NormalizeLfMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (TryGetMenuItemClipboardItem(sender, out var item))
        {
            ReplaceWithDetectedText(item, TextTransformer.NormalizeLineEndings(item.Preview, "\n"));
        }
    }

    private void NormalizeWhitespaceMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (TryGetMenuItemClipboardItem(sender, out var item))
        {
            ReplaceWithDetectedText(item, TextTransformer.NormalizeWhitespace(item.Preview));
        }
    }

    private static bool TryGetMenuItemClipboardItem(object sender, out ClipboardItem item)
    {
        if (sender is MenuItem menuItem &&
            ItemsControl.ItemsControlFromItemContainer(menuItem) is ContextMenu
            {
                PlacementTarget: Button { Tag: ClipboardItem clipboardItem }
            })
        {
            item = clipboardItem;
            return true;
        }

        item = null!;
        return false;
    }

    private void ReplaceWithDetectedText(ClipboardItem existingItem, string text)
    {
        var replacement = _detectorPipeline.Detect(ClipboardContent.FromText(text));
        var existingIndex = ClipboardItems.IndexOf(existingItem);
        if (replacement is null || existingIndex < 0)
        {
            return;
        }

        replacement.PreserveOriginalText(existingItem.OriginalText);
        replacement.UsesScrollablePreview = !replacement.IsLink;
        replacement.IsSaved = existingItem.IsSaved;
        ClipboardItems[existingIndex] = replacement;
    }

    private void Link_RequestNavigate(object sender, RequestNavigateEventArgs e)
    {
        OpenLink(e.Uri);
        e.Handled = true;
    }

    private void OpenLink(Uri uri)
    {
        try
        {
            Process.Start(new ProcessStartInfo(uri.AbsoluteUri)
            {
                UseShellExecute = true
            });
        }
        catch (Win32Exception exception)
        {
            MessageBox.Show(
                this,
                $"Clippy could not open the link.{Environment.NewLine}{exception.Message}",
                "Unable to open link",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private async void CopyItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: ClipboardItem item })
        {
            return;
        }

        const int maximumAttempts = 4;
        for (var attempt = 1; attempt <= maximumAttempts; attempt++)
        {
            try
            {
                switch (item.Content.Kind)
                {
                    case ClipboardContentKind.Text:
                        Clipboard.SetText(item.Preview);
                        break;
                    case ClipboardContentKind.Image when item.Content.Image is not null:
                        Clipboard.SetImage(item.Content.Image);
                        break;
                    case ClipboardContentKind.Files when item.Content.Files is not null:
                        var files = new StringCollection();
                        files.AddRange(item.Content.Files.ToArray());
                        Clipboard.SetFileDropList(files);
                        break;
                }

                return;
            }
            catch (ExternalException) when (attempt < maximumAttempts)
            {
                await Task.Delay(40 * attempt);
            }
            catch (ExternalException exception)
            {
                Debug.WriteLine($"Unable to copy the history item: {exception}");
                return;
            }
        }
    }

    private void RemoveItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: ClipboardItem item })
        {
            ClipboardItems.Remove(item);
        }
    }

    private void ToggleSavedItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: ClipboardItem item })
        {
            return;
        }

        _isPersistingSavedItems = true;
        item.IsSaved = !item.IsSaved;
        _isPersistingSavedItems = false;

        if (!TryPersistSavedItems())
        {
            _isPersistingSavedItems = true;
            item.IsSaved = !item.IsSaved;
            _isPersistingSavedItems = false;
        }
    }

    private void LoadSavedItems()
    {
        _isLoadingSavedItems = true;
        try
        {
            foreach (var item in _secureStorage.Load(_detectorPipeline))
            {
                ClipboardItems.Add(item);
            }
        }
        catch (Exception exception) when (
            exception is IOException or
            UnauthorizedAccessException or
            CryptographicException or
            JsonException or
            InvalidDataException or
            FormatException)
        {
            ShowSecureStorageError("Clippy could not load the securely saved items.", exception);
        }
        finally
        {
            _isLoadingSavedItems = false;
        }
    }

    private void ClipboardItems_CollectionChanged(
        object? sender,
        NotifyCollectionChangedEventArgs e)
    {
        if (e.OldItems is not null)
        {
            foreach (ClipboardItem item in e.OldItems)
            {
                item.PropertyChanged -= ClipboardItem_PropertyChanged;
            }
        }

        if (e.NewItems is not null)
        {
            foreach (ClipboardItem item in e.NewItems)
            {
                item.PropertyChanged += ClipboardItem_PropertyChanged;
            }
        }

        if (!_isLoadingSavedItems)
        {
            TryPersistSavedItems();
        }
    }

    private void ClipboardItem_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_isPersistingSavedItems ||
            sender is not ClipboardItem item ||
            (!item.IsSaved && e.PropertyName != nameof(ClipboardItem.IsSaved)))
        {
            return;
        }

        TryPersistSavedItems();
    }

    private bool TryPersistSavedItems()
    {
        try
        {
            _secureStorage.Save(ClipboardItems);
            return true;
        }
        catch (Exception exception) when (
            exception is IOException or
            UnauthorizedAccessException or
            CryptographicException)
        {
            ShowSecureStorageError("Clippy could not update the securely saved items.", exception);
            return false;
        }
    }

    private void ShowSecureStorageError(string message, Exception exception)
    {
        MessageBox.Show(
            this,
            $"{message}{Environment.NewLine}{exception.Message}",
            "Secure storage error",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AddClipboardFormatListener(IntPtr hwnd);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RemoveClipboardFormatListener(IntPtr hwnd);
}
