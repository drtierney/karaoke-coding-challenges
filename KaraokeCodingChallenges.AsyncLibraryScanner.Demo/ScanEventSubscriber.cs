using KaraokeCodingChallenges.IncrementalScanning;
using KaraokeCodingChallenges.IncrementalScanning.Events;

namespace KaraokeCodingChallenges.AsyncLibraryScanner.Demo;

public sealed class ScanEventSubscriber : IDisposable
{
    private readonly AsyncLibraryScanService _scanService;

    public ScanEventSubscriber(AsyncLibraryScanService scanService)
    {
        _scanService = scanService;

        _scanService.ScanStarted += OnScanStarted;
        _scanService.ScanCompleted += OnScanCompleted;
        _scanService.ScanCancelled += OnScanCancelled;
        _scanService.ScanFailed += OnScanFailed;
    }

    private void OnScanStarted(
        object? sender,
        ScanStartedEventArgs e)
    {
        Console.WriteLine(
            $"Scan started: {e.FolderPath} | " +
            $"Source ID: {e.SourceId} | " +
            $"Karaoke: {e.IsKaraoke}");
    }

    private void OnScanCompleted(
        object? sender,
        ScanCompletedEventArgs e)
    {
        Console.WriteLine(
            $"Scan completed: {e.FolderPath} | " +
            $"Source ID: {e.SourceId} | " +
            $"Total: {e.Scan.Total}, " +
            $"Added: {e.Scan.Added}, " +
            $"Updated: {e.Scan.Updated}, " +
            $"Skipped: {e.Scan.Skipped}, " +
            $"Failed: {e.Scan.Failed}");
    }

    private void OnScanCancelled(
        object? sender,
        ScanCancelledEventArgs e)
    {
        Console.WriteLine(
            $"Scan cancelled: {e.FolderPath} | " +
            $"Source ID: {e.SourceId}");
    }

    private void OnScanFailed(
        object? sender,
        ScanFailedEventArgs e)
    {
        Console.WriteLine(
            $"Scan failed: {e.FolderPath} | " +
            $"Source ID: {e.SourceId} | " +
            $"Error: {e.Exception.Message}");
    }

    public void Dispose()
    {
        _scanService.ScanStarted -= OnScanStarted;
        _scanService.ScanCompleted -= OnScanCompleted;
        _scanService.ScanCancelled -= OnScanCancelled;
        _scanService.ScanFailed -= OnScanFailed;
    }
}
