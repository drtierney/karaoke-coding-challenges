using KaraokeCodingChallenges.IncrementalScanning.Models;
using KaraokeCodingChallenges.MetadataReader;

namespace KaraokeCodingChallenges.IncrementalScanning.Tests;

internal sealed class FakeLibraryScanOrchestrationService : ILibraryScanOrchestrationService
{
    private readonly LibraryReconciliationResult _reconciliation;
    private readonly IncrementalScanSummary _scan;

    public int ProcessLibraryAsyncCallCount { get; private set; }
    public long ReceivedSourceId { get; private set; }
    public IReadOnlyCollection<string>? ReceivedScannedPaths { get; private set; }
    public bool ReceivedDiscoveryCompletedSuccessfully { get; private set; }
    public IMetadataReader? ReceivedMetadataReader { get; private set; }
    public bool ReceivedIsKaraoke { get; private set; }
    public IProgress<ScanProgress>? ReceivedProgress { get; private set; }
    public CancellationToken ReceivedCancellationToken { get; private set; }

    public FakeLibraryScanOrchestrationService(
        LibraryReconciliationResult reconciliation,
        IncrementalScanSummary scan)
    {
        _reconciliation = reconciliation;
        _scan = scan;
    }

    public LibraryReconciliationResult Reconcile(
        long sourceId,
        IReadOnlyCollection<string> scannedPaths,
        bool discoveryCompletedSuccessfully,
        CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException();
    }

    public (LibraryReconciliationResult Reconciliation, IncrementalScanSummary Scan)
        ProcessLibrary(
            long sourceId,
            IReadOnlyCollection<string> scannedPaths,
            bool discoveryCompletedSuccessfully,
            IMetadataReader metadataReader,
            bool isKaraoke = false,
            IProgress<ScanProgress>? progress = null,
            CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException();
    }

    public Task<(LibraryReconciliationResult Reconciliation, IncrementalScanSummary Scan)> ProcessLibraryAsync(
        long sourceId,
        IReadOnlyCollection<string> scannedPaths,
        bool discoveryCompletedSuccessfully,
        IMetadataReader metadataReader,
        bool isKaraoke = false,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ProcessLibraryAsyncCallCount++;
        ReceivedSourceId = sourceId;
        ReceivedScannedPaths = scannedPaths;
        ReceivedDiscoveryCompletedSuccessfully = discoveryCompletedSuccessfully;
        ReceivedMetadataReader = metadataReader;
        ReceivedIsKaraoke = isKaraoke;
        ReceivedProgress = progress;
        ReceivedCancellationToken = cancellationToken;

        return Task.FromResult(
            (Reconciliation: _reconciliation, Scan: _scan));
    }
}
