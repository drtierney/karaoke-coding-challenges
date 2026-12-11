using KaraokeCodingChallenges.IncrementalScanning.Enums;
using KaraokeCodingChallenges.IncrementalScanning.Models;
using KaraokeCodingChallenges.LibraryScanner;
using KaraokeCodingChallenges.MetadataReader;

namespace KaraokeCodingChallenges.IncrementalScanning;

public class AsyncLibraryScanService
{
    private readonly LibraryScannerService _scanner;
    private readonly LibraryScanOrchestrationService _orchestrationService;

    public AsyncLibraryScanService(
        LibraryScannerService scanner,
        LibraryScanOrchestrationService orchestrationService)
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

        // Return the results.
        return results;
    }
}
