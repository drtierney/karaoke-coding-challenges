using KaraokeCodingChallenges.IncrementalScanning.Models;
using KaraokeCodingChallenges.MetadataReader;

namespace KaraokeCodingChallenges.IncrementalScanning;

public interface ILibraryScanOrchestrationService
{
    LibraryReconciliationResult Reconcile(
        long sourceId,
        IReadOnlyCollection<string> scannedPaths,
        bool discoveryCompletedSuccessfully,
        CancellationToken cancellationToken = default);

    (LibraryReconciliationResult Reconciliation, IncrementalScanSummary Scan)
        ProcessLibrary(
            long sourceId,
            IReadOnlyCollection<string> scannedPaths,
            bool discoveryCompletedSuccessfully,
            IMetadataReader metadataReader,
            bool isKaraoke = false,
            IProgress<ScanProgress>? progress = null,
            CancellationToken cancellationToken = default);

    Task<(LibraryReconciliationResult Reconciliation, IncrementalScanSummary Scan)> ProcessLibraryAsync(
        long sourceId,
        IReadOnlyCollection<string> scannedPaths,
        bool discoveryCompletedSuccessfully,
        IMetadataReader metadataReader,
        bool isKaraoke = false,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default);
}
