using KaraokeCodingChallenges.LibraryScanner;

namespace KaraokeCodingChallenges.LibraryScanner.Tests;

public class LibraryScannerCancellationTests
{
    [Fact]
    public void Scan_WhenTokenAlreadyCancelled_ThrowsOperationCanceledException()
    {
        LibraryScannerService scanner = new();

        using CancellationTokenSource cancellationTokenSource = new();

        cancellationTokenSource.Cancel();

        Assert.Throws<OperationCanceledException>(() =>
            scanner.Scan(
                Path.GetTempPath(),
                cancellationTokenSource.Token));
    }

    [Fact]
    public void Scan_WhenDirectoryDoesNotExistAndTokenCancelled_ThrowsOperationCanceledException()
    {
        LibraryScannerService scanner = new();

        string folderPath = Path.Combine(
            Path.GetTempPath(),
            Guid.NewGuid().ToString());

        using CancellationTokenSource cancellationTokenSource = new();

        cancellationTokenSource.Cancel();

        Assert.Throws<OperationCanceledException>(() =>
            scanner.Scan(
                folderPath,
                cancellationTokenSource.Token));
    }

    [Fact]
    public async Task ScanAsync_WhenTokenAlreadyCancelled_ReturnsCancelledTask()
    {
        LibraryScannerService scanner = new();

        using CancellationTokenSource cancellationTokenSource = new();

        cancellationTokenSource.Cancel();

        Task<List<string>> scanTask = scanner.ScanAsync(
            Path.GetTempPath(),
            cancellationTokenSource.Token);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            async () => await scanTask);

        Assert.True(scanTask.IsCanceled);
    }

    [Fact]
    public async Task ScanAsync_WhenTokenNotCancelled_ReturnsSupportedFiles()
    {
        LibraryScannerService scanner = new();

        string folderPath = Path.Combine(
            Path.GetTempPath(),
            Guid.NewGuid().ToString());

        Directory.CreateDirectory(folderPath);

        try
        {
            string mp3Path = Path.Combine(folderPath, "Song.mp3");
            string txtPath = Path.Combine(folderPath, "Notes.txt");

            File.WriteAllText(mp3Path, string.Empty);
            File.WriteAllText(txtPath, string.Empty);

            using CancellationTokenSource cancellationTokenSource = new();

            List<string> files = await scanner.ScanAsync(
                folderPath,
                cancellationTokenSource.Token);

            Assert.Single(files);
            Assert.Contains(mp3Path, files);
            Assert.DoesNotContain(txtPath, files);
        }
        finally
        {
            Directory.Delete(folderPath, recursive: true);
        }
    }
}
