using KaraokeCodingChallenges.IncrementalScanning.Enums;
using KaraokeCodingChallenges.IncrementalScanning.Models;
using KaraokeCodingChallenges.IncrementalScanning.Services;
using KaraokeCodingChallenges.KaraokeFilePairing;
using KaraokeCodingChallenges.MediaLibraryDatabase.Models;
using KaraokeCodingChallenges.MediaLibraryDatabase.Repositories;
using KaraokeCodingChallenges.MetadataReader;

namespace KaraokeCodingChallenges.IncrementalScanning;

public class LibraryScanOrchestrationService : ILibraryScanOrchestrationService
{
    private readonly MediaTrackRepository _repository;
    private readonly FileFingerprintProvider _fingerprintProvider;
    private readonly LibraryReconciliationService _reconciliationService;
    private readonly LibraryReconciliationPersistenceService _reconciliationPersistenceService;
    private readonly IncrementalScanService _incrementalScanService;
    private readonly IKaraokeFileRepository _karaokeFileRepository;

    public LibraryScanOrchestrationService(
        MediaTrackRepository repository,
        FileFingerprintProvider fingerprintProvider,
        LibraryReconciliationService reconciliationService,
        LibraryReconciliationPersistenceService reconciliationPersistenceService,
        IncrementalScanService incrementalScanService,
        IKaraokeFileRepository karaokeFileRepository)
    {
        _repository = repository;
        _fingerprintProvider = fingerprintProvider;
        _reconciliationService = reconciliationService;
        _reconciliationPersistenceService = reconciliationPersistenceService;
        _incrementalScanService = incrementalScanService;
        _karaokeFileRepository = karaokeFileRepository;
    }

    public LibraryReconciliationResult Reconcile(
        long sourceId,
        IReadOnlyCollection<string> scannedPaths,
        bool discoveryCompletedSuccessfully,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        IReadOnlyList<MediaTrackRecord> storedTracks = _repository.GetBySourceId(sourceId);

        cancellationToken.ThrowIfCancellationRequested();

        if (!discoveryCompletedSuccessfully)
        {
            LibraryReconciliationResult incompleteResult =
                _reconciliationService.Reconcile(
                    sourceId,
                    storedTracks,
                    scannedPaths,
                    scanCompletedSuccessfully: false);

            cancellationToken.ThrowIfCancellationRequested();

            return incompleteResult;
        }

        HashSet<string> storedPaths = new(storedTracks.Select(track => track.FilePath), StringComparer.OrdinalIgnoreCase);

        cancellationToken.ThrowIfCancellationRequested();

        List<FileFingerprint> newFiles = [];

        foreach (string path in scannedPaths)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (storedPaths.Contains(path))
            {
                continue;
            }

            FileFingerprint fingerprint = _fingerprintProvider.GetFingerprint(path);

            newFiles.Add(fingerprint);
        }

        cancellationToken.ThrowIfCancellationRequested();

        LibraryReconciliationResult result = _reconciliationService.Reconcile(
            sourceId,
            storedTracks,
            scannedPaths,
            scanCompletedSuccessfully: true,
            newFiles: newFiles);

        cancellationToken.ThrowIfCancellationRequested();

        _reconciliationPersistenceService.Apply(result);

        return result;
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
        cancellationToken.ThrowIfCancellationRequested();

        if (!discoveryCompletedSuccessfully)
        {
            throw new InvalidOperationException("Cannot process a library when filesystem discovery is incomplete.");
        }

        List<string> audioPaths = [];

        foreach (string path in scannedPaths)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!isKaraoke || string.Equals(Path.GetExtension(path), ".mp3", StringComparison.OrdinalIgnoreCase))
            {
                audioPaths.Add(path);
            }
        }

        cancellationToken.ThrowIfCancellationRequested();

        Dictionary<string, string> cdgPathsByMp3 = new(StringComparer.OrdinalIgnoreCase);

        if (isKaraoke)
        {
            KaraokeFilePairingService pairingService = new();

            pairingService.PairFiles(scannedPaths);

            cancellationToken.ThrowIfCancellationRequested();

            foreach (KaraokeFilePair pair in pairingService.MatchedPairs)
            {
                cancellationToken.ThrowIfCancellationRequested();

                cdgPathsByMp3[pair.Mp3FilePath] = pair.CdgFilePath;
            }
        }

        cancellationToken.ThrowIfCancellationRequested();

        progress?.Report(new ScanProgress
        {
            Stage = ScanStage.Reconciling,
            TotalFiles = audioPaths.Count,
            ProcessedFiles = 0,
            CurrentFilePath = null
        });

        cancellationToken.ThrowIfCancellationRequested();

        LibraryReconciliationResult reconciliation = Reconcile(
            sourceId,
            audioPaths,
            discoveryCompletedSuccessfully,
            cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();

        IncrementalScanSummary scan = _incrementalScanService.ProcessFiles(
            audioPaths,
            sourceId,
            metadataReader,
            isKaraoke,
            cdgPathsByMp3,
            progress,
            cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();

        if (isKaraoke)
        {
            progress?.Report(new ScanProgress
            {
                Stage = ScanStage.Synchronizing,
                TotalFiles = audioPaths.Count,
                ProcessedFiles = scan.Total,
                CurrentFilePath = null
            });

            cancellationToken.ThrowIfCancellationRequested();

            SynchronizeCdgRelationships(sourceId, scannedPaths, cancellationToken);
        }

        cancellationToken.ThrowIfCancellationRequested();

        progress?.Report(new ScanProgress
        {
            Stage = ScanStage.Completed,
            TotalFiles = audioPaths.Count,
            ProcessedFiles = scan.Total,
            CurrentFilePath = null
        });

        return (reconciliation, scan);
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
        return Task.Run(() => ProcessLibrary(
            sourceId,
            scannedPaths,
            discoveryCompletedSuccessfully,
            metadataReader,
            isKaraoke,
            progress, 
            cancellationToken), cancellationToken);
    }

    private void SynchronizeCdgRelationships(
        long sourceId,
        IReadOnlyCollection<string> scannedPaths,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        KaraokeFilePairingService karaokeFilePairingService = new();

        karaokeFilePairingService.PairFiles(scannedPaths);

        cancellationToken.ThrowIfCancellationRequested();

        foreach (KaraokeFilePair pair in karaokeFilePairingService.MatchedPairs)
        {
            cancellationToken.ThrowIfCancellationRequested();

            MediaTrackRecord? track = _repository.GetByFilePath(pair.Mp3FilePath);

            cancellationToken.ThrowIfCancellationRequested();

            if (track is null || track.SourceId != sourceId || !track.IsAvailable)
            {
                continue;
            }

            string? existingCdgPath = _karaokeFileRepository.GetByTrackId(track.Id);

            cancellationToken.ThrowIfCancellationRequested();

            if (string.Equals(existingCdgPath, pair.CdgFilePath, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            // Upsert only when the relationship is new or different.
            _karaokeFileRepository.Upsert(track.Id, pair.CdgFilePath);
        }

        foreach (string path in karaokeFilePairingService.UnmatchedMp3Files)
        {
            cancellationToken.ThrowIfCancellationRequested();

            MediaTrackRecord? track = _repository.GetByFilePath(path);

            cancellationToken.ThrowIfCancellationRequested();

            if (track is null || track.SourceId != sourceId || !track.IsAvailable)
            {
                continue;
            }

            _karaokeFileRepository.DeleteByTrackId(track.Id);
        }

        cancellationToken.ThrowIfCancellationRequested();
    }
}
