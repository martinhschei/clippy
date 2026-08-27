using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Media.Imaging;
using Clippy.Detectors;
using Clippy.Models;

namespace Clippy.Services;

public sealed class SecureClipboardStorage
{
    private static readonly byte[] Entropy =
        "Clippy.SecureClipboardStorage.v1"u8.ToArray();

    private readonly string _storagePath;

    public SecureClipboardStorage(string? storagePath = null)
    {
        _storagePath = storagePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Clippy",
            "clipboard-items.dat");
    }

    public IReadOnlyList<ClipboardItem> Load(ClipboardDetectorPipeline detectorPipeline)
    {
        if (!File.Exists(_storagePath))
        {
            return [];
        }

        var encryptedData = File.ReadAllBytes(_storagePath);
        byte[]? serializedData = null;

        try
        {
            serializedData = ProtectedData.Unprotect(
                encryptedData,
                Entropy,
                DataProtectionScope.CurrentUser);

            var records = JsonSerializer.Deserialize<PersistedClipboardItem[]>(serializedData)
                ?? throw new InvalidDataException("The saved clipboard data is empty.");

            return records.Select(record => RestoreItem(record, detectorPipeline)).ToArray();
        }
        finally
        {
            CryptographicOperations.ZeroMemory(encryptedData);
            if (serializedData is not null)
            {
                CryptographicOperations.ZeroMemory(serializedData);
            }
        }
    }

    public void Save(IEnumerable<ClipboardItem> items)
    {
        var records = items
            .Where(item => item.IsSaved)
            .Select(CreateRecord)
            .ToArray();

        if (records.Length == 0)
        {
            if (File.Exists(_storagePath))
            {
                File.Delete(_storagePath);
            }

            return;
        }

        var directory = Path.GetDirectoryName(_storagePath)
            ?? throw new InvalidOperationException("The secure storage path has no directory.");
        Directory.CreateDirectory(directory);

        var serializedData = JsonSerializer.SerializeToUtf8Bytes(records);
        byte[]? encryptedData = null;
        var temporaryPath = _storagePath + ".tmp";

        try
        {
            encryptedData = ProtectedData.Protect(
                serializedData,
                Entropy,
                DataProtectionScope.CurrentUser);

            File.WriteAllBytes(temporaryPath, encryptedData);
            File.Move(temporaryPath, _storagePath, overwrite: true);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(serializedData);
            if (encryptedData is not null)
            {
                CryptographicOperations.ZeroMemory(encryptedData);
            }

            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }

    private static PersistedClipboardItem CreateRecord(ClipboardItem item)
    {
        string? encodedImage = null;
        if (item.Content.Image is not null)
        {
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(item.Content.Image));

            using var stream = new MemoryStream();
            encoder.Save(stream);
            encodedImage = Convert.ToBase64String(stream.GetBuffer(), 0, (int)stream.Length);
        }

        return new PersistedClipboardItem(
            item.Content.Kind,
            item.Content.Text,
            encodedImage,
            item.Content.Files?.ToArray(),
            item.Preview,
            item.OriginalText,
            item.IsTransformedText,
            item.UsesScrollablePreview,
            item.CopiedAt);
    }

    private static ClipboardItem RestoreItem(
        PersistedClipboardItem record,
        ClipboardDetectorPipeline detectorPipeline)
    {
        var content = record.ContentKind switch
        {
            ClipboardContentKind.Text when record.Text is not null =>
                ClipboardContent.FromText(record.Text),
            ClipboardContentKind.Image when record.EncodedImage is not null =>
                ClipboardContent.FromImage(DecodeImage(record.EncodedImage)),
            ClipboardContentKind.Files when record.Files is not null =>
                ClipboardContent.FromFiles(record.Files),
            _ => throw new InvalidDataException("A saved clipboard item is incomplete.")
        };

        var item = detectorPipeline.Detect(content)
            ?? throw new InvalidDataException("A saved clipboard item could not be restored.");
        item.RestorePersistedState(
            record.Preview,
            record.OriginalText,
            record.IsTransformedText,
            record.UsesScrollablePreview,
            record.CopiedAt);
        return item;
    }

    private static BitmapSource DecodeImage(string encodedImage)
    {
        var imageBytes = Convert.FromBase64String(encodedImage);
        try
        {
            using var stream = new MemoryStream(imageBytes);
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.StreamSource = stream;
            image.EndInit();
            image.Freeze();
            return image;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(imageBytes);
        }
    }

    private sealed record PersistedClipboardItem(
        ClipboardContentKind ContentKind,
        string? Text,
        string? EncodedImage,
        string[]? Files,
        string Preview,
        string? OriginalText,
        bool IsTransformedText,
        bool UsesScrollablePreview,
        DateTime CopiedAt);
}
