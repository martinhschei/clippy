using System.Text;
using Clippy.Detectors;
using Clippy.Models;
using Clippy.Services;

namespace Clippy.Tests;

public sealed class SecureClipboardStorageTests : IDisposable
{
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(),
        $"Clippy.Tests.{Guid.NewGuid():N}");

    [Fact]
    public void SavedTextIsEncryptedAndRestored()
    {
        const string secret = "a secret clipboard value";
        var path = Path.Combine(_directory, "clipboard-items.dat");
        var storage = new SecureClipboardStorage(path);
        var item = ClipboardDetectorPipeline.CreateDefault().Detect(
            ClipboardContent.FromText(secret))!;
        item.IsSaved = true;
        item.Preview = "transformed secret";
        item.IsTransformedText = true;

        storage.Save([item]);

        var storedBytes = File.ReadAllBytes(path);
        Assert.DoesNotContain(secret, Encoding.UTF8.GetString(storedBytes));

        var restored = Assert.Single(
            storage.Load(ClipboardDetectorPipeline.CreateDefault()));
        Assert.True(restored.IsSaved);
        Assert.Equal(secret, restored.OriginalText);
        Assert.Equal("transformed secret", restored.Preview);
        Assert.True(restored.IsTransformedText);
    }

    [Fact]
    public void RemovingAllSavedItemsDeletesSecureStorage()
    {
        var path = Path.Combine(_directory, "clipboard-items.dat");
        var storage = new SecureClipboardStorage(path);
        var item = ClipboardDetectorPipeline.CreateDefault().Detect(
            ClipboardContent.FromText("saved"))!;
        item.IsSaved = true;
        storage.Save([item]);

        item.IsSaved = false;
        storage.Save([item]);

        Assert.False(File.Exists(path));
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }
}
