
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
            bool isKaraoke = false)
    {
        // Validate directory before discovery.
        if (!Directory.Exists(folderPath))
        {
            throw new DirectoryNotFoundException($"Library directory not found: {folderPath}");
        }

        // Discover files.
        List<string> scannedPaths = await _scanner.ScanAsync(folderPath);

        // Process discovered files.

        var results = await _orchestrationService.ProcessLibraryAsync(
            sourceId,
            scannedPaths,
            discoveryCompletedSuccessfully:true,
            metadataReader,
            isKaraoke);

        // Return the results.
        return results;
    }
}
