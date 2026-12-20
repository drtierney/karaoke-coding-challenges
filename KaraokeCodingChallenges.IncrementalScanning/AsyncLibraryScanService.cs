using System.Diagnostics;
using KaraokeCodingChallenges.IncrementalScanning.Enums;
using KaraokeCodingChallenges.IncrementalScanning.Events;
using KaraokeCodingChallenges.IncrementalScanning.Models;
using KaraokeCodingChallenges.LibraryScanner;
using KaraokeCodingChallenges.MetadataReader;

namespace KaraokeCodingChallenges.IncrementalScanning;

public class AsyncLibraryScanService
{
    private readonly ILibraryScannerService _scanner;
    private readonly ILibraryScanOrchestrationService _orchestrationService;
    
    public event EventHandler<ScanStartedEventArgs>? ScanStarted;
    public event EventHandler<ScanCompletedEventArgs>? ScanCompleted;
    public event EventHandler<ScanCancelledEventArgs>? ScanCancelled;
    public event EventHandler<ScanFailedEventArgs>? ScanFailed;

    public AsyncLibraryScanService(
        ILibraryScannerService scanner,
        ILibraryScanOrchestrationService orchestrationService)
    {
        _scanner = scanner;
        _orchestrationService = orchestrationService;
    }

    public async Task<(LibraryReconciliationResult Reconciliation, IncrementalScanSummary Scan)> ScanLibraryAsync(
            string folderPath,
            long sourceId,
            IMetadataReader metadataReader,
            bool isKaraoke = false,
            IProgress<ScanProgress>? progress = null,
            CancellationToken cancellationToken = default)
    {
        // Notify subscribers of every scan attempt, including pre-cancelled scans.
        RaiseEvent(
            ScanStarted,
            new ScanStartedEventArgs(folderPath, sourceId, isKaraoke));

        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Validate directory before discovery.
            if (!Directory.Exists(folderPath))
            {
                throw new DirectoryNotFoundException($"Library directory not found: {folderPath}");
            }

            progress?.Report(new ScanProgress
            {
                Stage = ScanStage.Discovering,
                TotalFiles = 0,
                ProcessedFiles = 0,
                CurrentFilePath = null
            });

            cancellationToken.ThrowIfCancellationRequested();

            // Discover files.
            List<string> scannedPaths = await _scanner.ScanAsync(folderPath, cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();

            // Process discovered files.
            var results = await _orchestrationService.ProcessLibraryAsync(
                sourceId,
                scannedPaths,
                discoveryCompletedSuccessfully: true,
                metadataReader,
                isKaraoke,
                progress,
                cancellationToken);

            RaiseEvent(
                ScanCompleted,
                new ScanCompletedEventArgs(folderPath, sourceId, results.Reconciliation, results.Scan));

            return results;
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            RaiseEvent(
                ScanCancelled,
                new ScanCancelledEventArgs(folderPath, sourceId));

            throw;
        }
        catch (Exception ex)
        {
            RaiseEvent(
                ScanFailed,
                new ScanFailedEventArgs(folderPath, sourceId, ex));

            throw;
        }
    }

    private void RaiseEvent<TEventArgs>(
        EventHandler<TEventArgs>? eventHandler,
        TEventArgs eventArgs)
        where TEventArgs : EventArgs
    {
        if (eventHandler is null)
        {
            return;
        }

        foreach (EventHandler<TEventArgs> handler in eventHandler.GetInvocationList())
        {
            try
            {
                handler(this, eventArgs);
            }
            catch (Exception ex)
            {
                Trace.TraceError($"Event subscriber failed: {ex}");
            }
        }
    }
}
