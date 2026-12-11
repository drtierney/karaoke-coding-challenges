using Microsoft.Data.Sqlite;
using KaraokeCodingChallenges.Configuration;
using KaraokeCodingChallenges.IncrementalScanning.Enums;
using KaraokeCodingChallenges.IncrementalScanning.Models;
using KaraokeCodingChallenges.IncrementalScanning.Services;
using KaraokeCodingChallenges.KaraokeFilePairing;
using KaraokeCodingChallenges.MediaLibraryDatabase;
using KaraokeCodingChallenges.MediaLibraryDatabase.Models;
using KaraokeCodingChallenges.MediaLibraryDatabase.Repositories;
using KaraokeCodingChallenges.MediaLibraryDatabase.Services;
using KaraokeCodingChallenges.MetadataReader;
using KaraokeCodingChallenges.ScanResult;
using KaraokeCodingChallenges.LibraryScanner;

namespace KaraokeCodingChallenges.IncrementalScanning.Tests;

public class LibraryScanOrchestrationCancellationTests : IDisposable
{
    private readonly string _directoryPath;
    private readonly string _connectionString;
    private readonly long _sourceId;

    private readonly MediaTrackRepository _trackRepository;
    private readonly KaraokeFileRepository _karaokeFileRepository;
    private readonly IncrementalScanService _incrementalScanService;
    private readonly LibraryScanOrchestrationService _service;

    public LibraryScanOrchestrationCancellationTests()
    {
        _directoryPath = Path.Combine(
            Path.GetTempPath(),
            $"orchestration-cancellation-{Guid.NewGuid():N}");

        Directory.CreateDirectory(_directoryPath);

        string databasePath = Path.Combine(
            _directoryPath,
            "library.db");

        _connectionString =
            $"Data Source={databasePath};Pooling=False";

        MediaLibraryDatabaseInitializer initializer =
            new(_connectionString);

        initializer.Initialize();

        LibrarySourceRepository sourceRepository =
            new(_connectionString);

        _sourceId = sourceRepository.Add(new LibrarySourceRecord
        {
            Path = _directoryPath,
            Type = LibrarySourceType.Music,
            Enabled = true
        });

        _trackRepository = new(_connectionString);
        _karaokeFileRepository = new(_connectionString);

        FileFingerprintProvider fingerprintProvider = new();
        FileChangeDetector changeDetector = new();

        ScannedTrackPersistenceService persistenceService =
            new(_trackRepository, _connectionString);

        KaraokeFilePairingService pairingService = new();

        KaraokeLibraryPersistenceService karaokePersistenceService =
            new(
                persistenceService,
                _karaokeFileRepository,
                pairingService,
                _connectionString);

        _incrementalScanService = new(
            _trackRepository,
            fingerprintProvider,
            changeDetector,
            persistenceService,
            karaokePersistenceService);

        LibraryReconciliationService reconciliationService = new();

        LibraryReconciliationPersistenceService reconciliationPersistenceService =
            new(_connectionString);

        _service = new LibraryScanOrchestrationService(
            _trackRepository,
            fingerprintProvider,
            reconciliationService,
            reconciliationPersistenceService,
            _incrementalScanService,
            _karaokeFileRepository);
    }

    [Fact]
    public void Reconcile_WhenTokenAlreadyCancelled_PreservesTrackAvailability()
    {
        MediaTrackRecord missingTrack = CreateMissingTrack();

        using CancellationTokenSource cancellationTokenSource = new();

        cancellationTokenSource.Cancel();

        Assert.Throws<OperationCanceledException>(() =>
            _service.Reconcile(
                _sourceId,
                [],
                discoveryCompletedSuccessfully: true,
                cancellationToken: cancellationTokenSource.Token));

        MediaTrackRecord? persistedTrack =
            _trackRepository.GetById(missingTrack.Id);

        Assert.NotNull(persistedTrack);
        Assert.True(persistedTrack.IsAvailable);
        Assert.Equal(missingTrack.Id, persistedTrack.Id);
        Assert.Equal(missingTrack.FilePath, persistedTrack.FilePath);

        Assert.Single(_trackRepository.GetBySourceId(_sourceId));
    }

    [Fact]
    public void ProcessLibrary_WhenTokenAlreadyCancelled_DoesNotProcessLibrary()
    {
        MediaTrackRecord missingTrack = CreateMissingTrack();

        string newFilePath = CreateTestFile("new-track.mp3");

        CountingMetadataReader metadataReader = new();
        RecordingProgress progress = new();

        using CancellationTokenSource cancellationTokenSource = new();

        cancellationTokenSource.Cancel();

        Assert.Throws<OperationCanceledException>(() =>
            _service.ProcessLibrary(
                _sourceId,
                [newFilePath],
                discoveryCompletedSuccessfully: true,
                metadataReader,
                progress: progress,
                cancellationToken: cancellationTokenSource.Token));

        Assert.Equal(0, metadataReader.ReadCount);
        Assert.Empty(progress.Reports);

        MediaTrackRecord? persistedTrack =
            _trackRepository.GetById(missingTrack.Id);

        Assert.NotNull(persistedTrack);
        Assert.True(persistedTrack.IsAvailable);

        Assert.Null(_trackRepository.GetByFilePath(newFilePath));
        Assert.Single(_trackRepository.GetBySourceId(_sourceId));
    }

    [Fact]
    public void ProcessLibrary_WhenCancelledAtReconciling_DoesNotApplyReconciliation()
    {
        MediaTrackRecord missingTrack = CreateMissingTrack();

        string newFilePath = CreateTestFile("new-track.mp3");

        CountingMetadataReader metadataReader = new();

        using CancellationTokenSource cancellationTokenSource = new();

        RecordingProgress progress = new(report =>
        {
            if (report.Stage == ScanStage.Reconciling)
            {
                cancellationTokenSource.Cancel();
            }
        });

        Assert.Throws<OperationCanceledException>(() =>
            _service.ProcessLibrary(
                _sourceId,
                [newFilePath],
                discoveryCompletedSuccessfully: true,
                metadataReader,
                progress: progress,
                cancellationToken: cancellationTokenSource.Token));

        Assert.True(cancellationTokenSource.IsCancellationRequested);

        ScanProgress reconciliationReport =
            Assert.Single(progress.Reports);

        Assert.Equal(ScanStage.Reconciling, reconciliationReport.Stage);

        Assert.Equal(0, metadataReader.ReadCount);

        // Reconciliation should not have modified availability.
        MediaTrackRecord? persistedTrack =
            _trackRepository.GetById(missingTrack.Id);

        Assert.NotNull(persistedTrack);
        Assert.True(persistedTrack.IsAvailable);

        // Incremental processing should not have started.
        Assert.Null(_trackRepository.GetByFilePath(newFilePath));
        Assert.Single(_trackRepository.GetBySourceId(_sourceId));

        Assert.DoesNotContain(
            progress.Reports,
            report => report.Stage == ScanStage.Completed);
    }

    [Fact]
    public void ProcessLibrary_WhenCancelledAtProcessing_PreservesReconciliationChanges()
    {
        MediaTrackRecord missingTrack = CreateMissingTrack();

        string newFilePath = CreateTestFile("new-track.mp3");

        CountingMetadataReader metadataReader = new();

        using CancellationTokenSource cancellationTokenSource = new();

        RecordingProgress progress = new(report =>
        {
            if (report.Stage == ScanStage.Processing &&
                report.ProcessedFiles == 0)
            {
                cancellationTokenSource.Cancel();
            }
        });

        Assert.Throws<OperationCanceledException>(() =>
            _service.ProcessLibrary(
                _sourceId,
                [newFilePath],
                discoveryCompletedSuccessfully: true,
                metadataReader,
                progress: progress,
                cancellationToken: cancellationTokenSource.Token));

        Assert.True(cancellationTokenSource.IsCancellationRequested);

        // Reconciliation completed before cancellation.
        MediaTrackRecord? persistedTrack =
            _trackRepository.GetById(missingTrack.Id);

        Assert.NotNull(persistedTrack);
        Assert.False(persistedTrack.IsAvailable);
        Assert.Equal(missingTrack.Id, persistedTrack.Id);
        Assert.Equal(missingTrack.FilePath, persistedTrack.FilePath);

        // No new metadata should have been extracted.
        Assert.Equal(0, metadataReader.ReadCount);
        Assert.Null(_trackRepository.GetByFilePath(newFilePath));

        Assert.Single(_trackRepository.GetBySourceId(_sourceId));

        Assert.Equal(
            new[] { ScanStage.Reconciling, ScanStage.Processing },
            progress.Reports.Select(report => report.Stage).ToArray());

        Assert.Equal(0, progress.Reports[^1].ProcessedFiles);

        Assert.DoesNotContain(
            progress.Reports,
            report => report.Stage == ScanStage.Completed);
    }

    [Fact]
    public void ProcessLibrary_WhenCancelledDuringProcessing_PreservesCompletedWork()
    {
        MediaTrackRecord missingTrack = CreateMissingTrack();

        string firstFilePath = CreateTestFile("track1.mp3");
        string secondFilePath = CreateTestFile("track2.mp3");
        string thirdFilePath = CreateTestFile("track3.mp3");

        string[] filePaths =
        [
            firstFilePath,
            secondFilePath,
            thirdFilePath
        ];

        using CancellationTokenSource cancellationTokenSource = new();

        CancellingMetadataReader metadataReader =
            new(cancellationTokenSource, cancelOnRead: 2);

        RecordingProgress progress = new();

        Assert.Throws<OperationCanceledException>(() =>
            _service.ProcessLibrary(
                _sourceId,
                filePaths,
                discoveryCompletedSuccessfully: true,
                metadataReader,
                progress: progress,
                cancellationToken: cancellationTokenSource.Token));

        Assert.Equal(2, metadataReader.ReadCount);

        // Previously committed reconciliation changes remain.
        MediaTrackRecord? missingTrackAfter =
            _trackRepository.GetById(missingTrack.Id);

        Assert.NotNull(missingTrackAfter);
        Assert.False(missingTrackAfter.IsAvailable);

        // The first new track completed successfully.
        MediaTrackRecord? firstTrack =
            _trackRepository.GetByFilePath(firstFilePath);

        Assert.NotNull(firstTrack);
        Assert.True(firstTrack.IsAvailable);
        Assert.NotNull(firstTrack.FileSize);
        Assert.NotNull(firstTrack.LastModifiedUtc);

        // The second track was cancelled and the third was not started.
        Assert.Null(_trackRepository.GetByFilePath(secondFilePath));
        Assert.Null(_trackRepository.GetByFilePath(thirdFilePath));

        // One unavailable track and one newly persisted track.
        Assert.Equal(2, _trackRepository.GetBySourceId(_sourceId).Count);

        Assert.Equal(
            new[]
            {
                ScanStage.Reconciling,
                ScanStage.Processing,
                ScanStage.Processing
            },
            progress.Reports.Select(report => report.Stage).ToArray());

        ScanProgress finalReport = progress.Reports[^1];

        Assert.Equal(1, finalReport.ProcessedFiles);
        Assert.Equal(3, finalReport.TotalFiles);
        Assert.Equal(firstFilePath, finalReport.CurrentFilePath);

        Assert.DoesNotContain(
            progress.Reports,
            report => report.Stage == ScanStage.Completed);
    }

    [Fact]
    public void ProcessLibrary_WhenTokenNotCancelled_CompletesReconciliationAndProcessing()
    {
        MediaTrackRecord missingTrack = CreateMissingTrack();

        string firstFilePath = CreateTestFile("track1.mp3");
        string secondFilePath = CreateTestFile("track2.mp3");

        CountingMetadataReader metadataReader = new();
        RecordingProgress progress = new();

        using CancellationTokenSource cancellationTokenSource = new();

        var (reconciliation, scan) = _service.ProcessLibrary(
            _sourceId,
            [firstFilePath, secondFilePath],
            discoveryCompletedSuccessfully: true,
            metadataReader,
            progress: progress,
            cancellationToken: cancellationTokenSource.Token);

        // Reconciliation.
        Assert.True(reconciliation.ScanCompletedSuccessfully);

        MediaTrackRecord reconciledTrack =
            Assert.Single(reconciliation.MissingTracks);

        Assert.Equal(missingTrack.Id, reconciledTrack.Id);
        Assert.Empty(reconciliation.MovedTracks);

        // Incremental scanning.
        Assert.Equal(2, scan.Total);
        Assert.Equal(2, scan.Added);
        Assert.Equal(0, scan.Updated);
        Assert.Equal(0, scan.Skipped);
        Assert.Equal(0, scan.Failed);

        Assert.Equal(2, metadataReader.ReadCount);

        // Database availability.
        MediaTrackRecord? missingTrackAfter =
            _trackRepository.GetById(missingTrack.Id);

        Assert.NotNull(missingTrackAfter);
        Assert.False(missingTrackAfter.IsAvailable);

        MediaTrackRecord? firstTrack =
            _trackRepository.GetByFilePath(firstFilePath);

        MediaTrackRecord? secondTrack =
            _trackRepository.GetByFilePath(secondFilePath);

        Assert.NotNull(firstTrack);
        Assert.NotNull(secondTrack);

        Assert.True(firstTrack.IsAvailable);
        Assert.True(secondTrack.IsAvailable);

        Assert.Equal(3, _trackRepository.GetBySourceId(_sourceId).Count);

        // Progress and successful completion.
        Assert.Equal(
            new[]
            {
                ScanStage.Reconciling,
                ScanStage.Processing,
                ScanStage.Processing,
                ScanStage.Processing,
                ScanStage.Completed
            },
            progress.Reports.Select(report => report.Stage).ToArray());

        ScanProgress completedReport = Assert.Single(
            progress.Reports,
            report => report.Stage == ScanStage.Completed);

        Assert.Equal(2, completedReport.TotalFiles);
        Assert.Equal(2, completedReport.ProcessedFiles);
        Assert.Equal(100d, completedReport.PercentageComplete);
        Assert.Null(completedReport.CurrentFilePath);

        Assert.Equal(ScanStage.Completed, progress.Reports[^1].Stage);
        Assert.False(cancellationTokenSource.IsCancellationRequested);
    }

    [Fact]
    public void ProcessLibrary_WhenCancelledBeforeSynchronization_DoesNotCreateCdgRelationship()
    {
        string mp3Path = CreateTestFile("Queen.mp3");

        CountingMetadataReader metadataReader = new();

        // Initial scan without a CDG companion.
        var initialResult = _service.ProcessLibrary(
            _sourceId,
            [mp3Path],
            discoveryCompletedSuccessfully: true,
            metadataReader,
            isKaraoke: true);

        Assert.Equal(1, initialResult.Scan.Added);

        MediaTrackRecord? track =
            _trackRepository.GetByFilePath(mp3Path);

        Assert.NotNull(track);
        Assert.Null(_karaokeFileRepository.GetByTrackId(track.Id));

        // Add the CDG without modifying the MP3.
        string cdgPath = CreateTestFile("Queen.cdg");

        using CancellationTokenSource cancellationTokenSource = new();

        RecordingProgress progress = new(report =>
        {
            if (report.Stage == ScanStage.Synchronizing)
            {
                cancellationTokenSource.Cancel();
            }
        });

        Assert.Throws<OperationCanceledException>(() =>
            _service.ProcessLibrary(
                _sourceId,
                [mp3Path, cdgPath],
                discoveryCompletedSuccessfully: true,
                metadataReader,
                isKaraoke: true,
                progress: progress,
                cancellationToken: cancellationTokenSource.Token));

        // No additional metadata extraction.
        Assert.Equal(1, metadataReader.ReadCount);

        // Synchronization must not create the relationship.
        Assert.Null(_karaokeFileRepository.GetByTrackId(track.Id));

        Assert.Equal(
            ScanStage.Synchronizing,
            progress.Reports[^1].Stage);

        Assert.DoesNotContain(
            progress.Reports,
            report => report.Stage == ScanStage.Completed);
    }

    [Fact]
    public void ProcessLibrary_WhenCancelledBeforeSynchronization_PreservesExistingCdgRelationship()
    {
        string mp3Path = CreateTestFile("Queen.mp3");
        string cdgPath = CreateTestFile("Queen.cdg");

        CountingMetadataReader metadataReader = new();

        // Establish the initial MP3 and CDG relationship.
        _service.ProcessLibrary(
            _sourceId,
            [mp3Path, cdgPath],
            discoveryCompletedSuccessfully: true,
            metadataReader,
            isKaraoke: true);

        MediaTrackRecord? track =
            _trackRepository.GetByFilePath(mp3Path);

        Assert.NotNull(track);

        Assert.Equal(
            cdgPath,
            _karaokeFileRepository.GetByTrackId(track.Id));

        File.Delete(cdgPath);

        using CancellationTokenSource cancellationTokenSource = new();

        RecordingProgress progress = new(report =>
        {
            if (report.Stage == ScanStage.Synchronizing)
            {
                cancellationTokenSource.Cancel();
            }
        });

        Assert.Throws<OperationCanceledException>(() =>
            _service.ProcessLibrary(
                _sourceId,
                [mp3Path],
                discoveryCompletedSuccessfully: true,
                metadataReader,
                isKaraoke: true,
                progress: progress,
                cancellationToken: cancellationTokenSource.Token));

        // Existing relationship remains because synchronization was cancelled.
        Assert.Equal(
            cdgPath,
            _karaokeFileRepository.GetByTrackId(track.Id));

        Assert.Equal(1, metadataReader.ReadCount);

        Assert.Equal(
            ScanStage.Synchronizing,
            progress.Reports[^1].Stage);

        Assert.DoesNotContain(
            progress.Reports,
            report => report.Stage == ScanStage.Completed);
    }

    [Fact]
    public void ProcessLibrary_WhenCancelledDuringCdgLookup_DoesNotUpsertRelationship()
    {
        string mp3Path = CreateTestFile("Queen.mp3");

        CountingMetadataReader metadataReader = new();

        _service.ProcessLibrary(
            _sourceId,
            [mp3Path],
            discoveryCompletedSuccessfully: true,
            metadataReader,
            isKaraoke: true);

        MediaTrackRecord? track =
            _trackRepository.GetByFilePath(mp3Path);

        Assert.NotNull(track);
        Assert.Null(_karaokeFileRepository.GetByTrackId(track.Id));

        string cdgPath = CreateTestFile("Queen.cdg");

        using CancellationTokenSource cancellationTokenSource = new();

        CancellingKaraokeFileRepository cancellingRepository =
            new(
                _karaokeFileRepository,
                afterLookup: () => cancellationTokenSource.Cancel());

        LibraryScanOrchestrationService service =
            CreateOrchestrationService(cancellingRepository);

        RecordingProgress progress = new();

        Assert.Throws<OperationCanceledException>(() =>
            service.ProcessLibrary(
                _sourceId,
                [mp3Path, cdgPath],
                discoveryCompletedSuccessfully: true,
                metadataReader,
                isKaraoke: true,
                progress: progress,
                cancellationToken: cancellationTokenSource.Token));

        Assert.Equal(1, cancellingRepository.LookupCount);
        Assert.Equal(0, cancellingRepository.UpsertCount);
        Assert.Equal(0, cancellingRepository.DeleteCount);

        Assert.Null(_karaokeFileRepository.GetByTrackId(track.Id));

        Assert.Equal(1, metadataReader.ReadCount);

        Assert.DoesNotContain(
            progress.Reports,
            report => report.Stage == ScanStage.Completed);
    }

    [Fact]
    public void ProcessLibrary_WhenCancelledAfterFirstCdgUpsert_PreservesCompletedRelationship()
    {
        string firstMp3Path = CreateTestFile("Queen.mp3");
        string secondMp3Path = CreateTestFile("Muse.mp3");

        CountingMetadataReader metadataReader = new();

        // Persist both MP3s without companion files.
        _service.ProcessLibrary(
            _sourceId,
            [firstMp3Path, secondMp3Path],
            discoveryCompletedSuccessfully: true,
            metadataReader,
            isKaraoke: true);

        MediaTrackRecord? firstTrack =
            _trackRepository.GetByFilePath(firstMp3Path);

        MediaTrackRecord? secondTrack =
            _trackRepository.GetByFilePath(secondMp3Path);

        Assert.NotNull(firstTrack);
        Assert.NotNull(secondTrack);

        Assert.Null(_karaokeFileRepository.GetByTrackId(firstTrack.Id));
        Assert.Null(_karaokeFileRepository.GetByTrackId(secondTrack.Id));

        string firstCdgPath = CreateTestFile("Queen.cdg");
        string secondCdgPath = CreateTestFile("Muse.cdg");

        using CancellationTokenSource cancellationTokenSource = new();

        CancellingKaraokeFileRepository cancellingRepository =
            new(
                _karaokeFileRepository,
                afterUpsert: () => cancellationTokenSource.Cancel());

        LibraryScanOrchestrationService service =
            CreateOrchestrationService(cancellingRepository);

        RecordingProgress progress = new();

        Assert.Throws<OperationCanceledException>(() =>
            service.ProcessLibrary(
                _sourceId,
                [
                firstMp3Path,
                firstCdgPath,
                secondMp3Path,
                secondCdgPath
                ],
                discoveryCompletedSuccessfully: true,
                metadataReader,
                isKaraoke: true,
                progress: progress,
                cancellationToken: cancellationTokenSource.Token));

        Assert.Equal(1, cancellingRepository.UpsertCount);
        Assert.Equal(1, cancellingRepository.LookupCount);

        string? firstRelationship =
            _karaokeFileRepository.GetByTrackId(firstTrack.Id);

        string? secondRelationship =
            _karaokeFileRepository.GetByTrackId(secondTrack.Id);

        // Exactly one relationship should have been committed.
        string?[] relationships =
        [
            firstRelationship,
        secondRelationship
        ];

        Assert.Single(
            relationships,
            relationship => relationship is not null);

        // Verify whichever relationship was persisted is correct.
        if (firstRelationship is not null)
        {
            Assert.Equal(firstCdgPath, firstRelationship);
        }

        if (secondRelationship is not null)
        {
            Assert.Equal(secondCdgPath, secondRelationship);
        }

        Assert.Equal(2, metadataReader.ReadCount);
        Assert.Equal(2, _trackRepository.GetBySourceId(_sourceId).Count);

        Assert.DoesNotContain(
            progress.Reports,
            report => report.Stage == ScanStage.Completed);
    }

    [Fact]
    public void ProcessLibrary_WhenCancelledAfterFirstCdgDeletion_PreservesOutstandingRelationship()
    {
        string firstMp3Path = CreateTestFile("Queen.mp3");
        string firstCdgPath = CreateTestFile("Queen.cdg");

        string secondMp3Path = CreateTestFile("Muse.mp3");
        string secondCdgPath = CreateTestFile("Muse.cdg");

        CountingMetadataReader metadataReader = new();

        // Establish both MP3 and CDG relationships.
        _service.ProcessLibrary(
            _sourceId,
            [
            firstMp3Path,
            firstCdgPath,
            secondMp3Path,
            secondCdgPath
            ],
            discoveryCompletedSuccessfully: true,
            metadataReader,
            isKaraoke: true);

        MediaTrackRecord? firstTrack =
            _trackRepository.GetByFilePath(firstMp3Path);

        MediaTrackRecord? secondTrack =
            _trackRepository.GetByFilePath(secondMp3Path);

        Assert.NotNull(firstTrack);
        Assert.NotNull(secondTrack);

        Assert.Equal(
            firstCdgPath,
            _karaokeFileRepository.GetByTrackId(firstTrack.Id));

        Assert.Equal(
            secondCdgPath,
            _karaokeFileRepository.GetByTrackId(secondTrack.Id));

        File.Delete(firstCdgPath);
        File.Delete(secondCdgPath);

        using CancellationTokenSource cancellationTokenSource = new();

        CancellingKaraokeFileRepository cancellingRepository =
            new(
                _karaokeFileRepository,
                afterDelete: () => cancellationTokenSource.Cancel());

        LibraryScanOrchestrationService service =
            CreateOrchestrationService(cancellingRepository);

        RecordingProgress progress = new();

        Assert.Throws<OperationCanceledException>(() =>
            service.ProcessLibrary(
                _sourceId,
                [firstMp3Path, secondMp3Path],
                discoveryCompletedSuccessfully: true,
                metadataReader,
                isKaraoke: true,
                progress: progress,
                cancellationToken: cancellationTokenSource.Token));

        Assert.Equal(1, cancellingRepository.DeleteCount);
        Assert.Equal(0, cancellingRepository.UpsertCount);

        string? firstRelationship =
            _karaokeFileRepository.GetByTrackId(firstTrack.Id);

        string? secondRelationship =
            _karaokeFileRepository.GetByTrackId(secondTrack.Id);

        string?[] relationships =
        [
            firstRelationship,
        secondRelationship
        ];

        // One relationship was deleted and one remains.
        Assert.Single(
            relationships,
            relationship => relationship is null);

        Assert.Single(
            relationships,
            relationship => relationship is not null);

        if (firstRelationship is not null)
        {
            Assert.Equal(firstCdgPath, firstRelationship);
        }

        if (secondRelationship is not null)
        {
            Assert.Equal(secondCdgPath, secondRelationship);
        }

        Assert.Equal(2, metadataReader.ReadCount);

        // Neither audio track should have been removed.
        Assert.NotNull(_trackRepository.GetById(firstTrack.Id));
        Assert.NotNull(_trackRepository.GetById(secondTrack.Id));

        Assert.Equal(2, _trackRepository.GetBySourceId(_sourceId).Count);

        Assert.DoesNotContain(
            progress.Reports,
            report => report.Stage == ScanStage.Completed);
    }

    [Fact]
    public void ProcessLibrary_WhenRestartedAfterCancelledSynchronization_CompletesRemainingRelationships()
    {
        string firstMp3Path = CreateTestFile("Queen.mp3");
        string secondMp3Path = CreateTestFile("Muse.mp3");

        CountingMetadataReader metadataReader = new();

        _service.ProcessLibrary(
            _sourceId,
            [firstMp3Path, secondMp3Path],
            discoveryCompletedSuccessfully: true,
            metadataReader,
            isKaraoke: true);

        MediaTrackRecord? firstTrack =
            _trackRepository.GetByFilePath(firstMp3Path);

        MediaTrackRecord? secondTrack =
            _trackRepository.GetByFilePath(secondMp3Path);

        Assert.NotNull(firstTrack);
        Assert.NotNull(secondTrack);

        string firstCdgPath = CreateTestFile("Queen.cdg");
        string secondCdgPath = CreateTestFile("Muse.cdg");

        string[] scannedPaths =
        [
            firstMp3Path,
        firstCdgPath,
        secondMp3Path,
        secondCdgPath
        ];

        using CancellationTokenSource cancellationTokenSource = new();

        CancellingKaraokeFileRepository cancellingRepository =
            new(
                _karaokeFileRepository,
                afterUpsert: () => cancellationTokenSource.Cancel());

        LibraryScanOrchestrationService cancellingService =
            CreateOrchestrationService(cancellingRepository);

        // Cancel after the first relationship is persisted.
        Assert.Throws<OperationCanceledException>(() =>
            cancellingService.ProcessLibrary(
                _sourceId,
                scannedPaths,
                discoveryCompletedSuccessfully: true,
                metadataReader,
                isKaraoke: true,
                cancellationToken: cancellationTokenSource.Token));

        Assert.Equal(1, cancellingRepository.UpsertCount);

        string?[] partialRelationships =
        [
            _karaokeFileRepository.GetByTrackId(firstTrack.Id),
            _karaokeFileRepository.GetByTrackId(secondTrack.Id)
        ];

        Assert.Single(
            partialRelationships,
            relationship => relationship is not null);

        // Restart with a fresh cancellation token and recording repository.
        using CancellationTokenSource restartTokenSource = new();

        CancellingKaraokeFileRepository restartRepository =
            new(_karaokeFileRepository);

        LibraryScanOrchestrationService restartService =
            CreateOrchestrationService(restartRepository);

        RecordingProgress progress = new();

        var result = restartService.ProcessLibrary(
            _sourceId,
            scannedPaths,
            discoveryCompletedSuccessfully: true,
            metadataReader,
            isKaraoke: true,
            progress: progress,
            cancellationToken: restartTokenSource.Token);

        // Both MP3s remain unchanged.
        Assert.Equal(2, result.Scan.Total);
        Assert.Equal(2, result.Scan.Skipped);
        Assert.Equal(0, result.Scan.Added);
        Assert.Equal(0, result.Scan.Updated);
        Assert.Equal(0, result.Scan.Failed);

        Assert.Equal(2, metadataReader.ReadCount);

        // Only the outstanding relationship required an upsert.
        Assert.Equal(1, restartRepository.UpsertCount);

        Assert.Equal(
            firstCdgPath,
            _karaokeFileRepository.GetByTrackId(firstTrack.Id));

        Assert.Equal(
            secondCdgPath,
            _karaokeFileRepository.GetByTrackId(secondTrack.Id));

        Assert.Equal(2, _trackRepository.GetBySourceId(_sourceId).Count);

        ScanProgress completedReport = Assert.Single(
            progress.Reports,
            report => report.Stage == ScanStage.Completed);

        Assert.Equal(100d, completedReport.PercentageComplete);
        Assert.Equal(ScanStage.Completed, progress.Reports[^1].Stage);
    }

    [Fact]
    public async Task ProcessLibraryAsync_WhenTokenAlreadyCancelled_ReturnsCancelledTask()
    {
        MediaTrackRecord missingTrack = CreateMissingTrack();

        string filePath = CreateTestFile("new-track.mp3");

        CountingMetadataReader metadataReader = new();
        RecordingProgress progress = new();

        using CancellationTokenSource cancellationTokenSource = new();

        cancellationTokenSource.Cancel();

        var scanTask = _service.ProcessLibraryAsync(
            _sourceId,
            [filePath],
            discoveryCompletedSuccessfully: true,
            metadataReader,
            progress: progress,
            cancellationToken: cancellationTokenSource.Token);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            async () => await scanTask);

        Assert.True(scanTask.IsCanceled);

        Assert.Empty(progress.Reports);
        Assert.Equal(0, metadataReader.ReadCount);

        MediaTrackRecord? persistedTrack =
            _trackRepository.GetById(missingTrack.Id);

        Assert.NotNull(persistedTrack);
        Assert.True(persistedTrack.IsAvailable);

        Assert.Null(_trackRepository.GetByFilePath(filePath));
        Assert.Single(_trackRepository.GetBySourceId(_sourceId));
    }

    [Fact]
    public async Task ScanLibraryAsync_WhenTokenAlreadyCancelled_ReturnsCancelledTask()
    {
        MediaTrackRecord missingTrack = CreateMissingTrack();

        string filePath = CreateTestFile("new-track.mp3");

        AsyncLibraryScanService service = CreateAsyncScanService();

        CountingMetadataReader metadataReader = new();
        RecordingProgress progress = new();

        using CancellationTokenSource cancellationTokenSource = new();

        cancellationTokenSource.Cancel();

        var scanTask = service.ScanLibraryAsync(
            _directoryPath,
            _sourceId,
            metadataReader,
            progress: progress,
            cancellationToken: cancellationTokenSource.Token);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            async () => await scanTask);

        Assert.True(scanTask.IsCanceled);

        Assert.Empty(progress.Reports);
        Assert.Equal(0, metadataReader.ReadCount);

        MediaTrackRecord? persistedTrack =
            _trackRepository.GetById(missingTrack.Id);

        Assert.NotNull(persistedTrack);
        Assert.True(persistedTrack.IsAvailable);

        Assert.Null(_trackRepository.GetByFilePath(filePath));
        Assert.Single(_trackRepository.GetBySourceId(_sourceId));
    }

    [Fact]
    public async Task ScanLibraryAsync_WhenCancelledAtDiscovering_DoesNotStartReconciliation()
    {
        MediaTrackRecord missingTrack = CreateMissingTrack();

        string filePath = CreateTestFile("new-track.mp3");

        AsyncLibraryScanService service = CreateAsyncScanService();

        CountingMetadataReader metadataReader = new();

        using CancellationTokenSource cancellationTokenSource = new();

        RecordingProgress progress = new(report =>
        {
            if (report.Stage == ScanStage.Discovering)
            {
                cancellationTokenSource.Cancel();
            }
        });

        var scanTask = service.ScanLibraryAsync(
            _directoryPath,
            _sourceId,
            metadataReader,
            progress: progress,
            cancellationToken: cancellationTokenSource.Token);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            async () => await scanTask);

        Assert.True(scanTask.IsCanceled);
        Assert.True(cancellationTokenSource.IsCancellationRequested);

        ScanProgress discoveryReport =
            Assert.Single(progress.Reports);

        Assert.Equal(ScanStage.Discovering, discoveryReport.Stage);
        Assert.Equal(0, discoveryReport.TotalFiles);
        Assert.Equal(0, discoveryReport.ProcessedFiles);

        Assert.Equal(0, metadataReader.ReadCount);

        MediaTrackRecord? persistedTrack =
            _trackRepository.GetById(missingTrack.Id);

        Assert.NotNull(persistedTrack);
        Assert.True(persistedTrack.IsAvailable);

        Assert.Null(_trackRepository.GetByFilePath(filePath));
        Assert.Single(_trackRepository.GetBySourceId(_sourceId));
    }

    [Fact]
    public async Task ScanLibraryAsync_WhenCancelledAtReconciling_PreservesTrackAvailability()
    {
        MediaTrackRecord missingTrack = CreateMissingTrack();

        string filePath = CreateTestFile("new-track.mp3");

        AsyncLibraryScanService service = CreateAsyncScanService();

        CountingMetadataReader metadataReader = new();

        using CancellationTokenSource cancellationTokenSource = new();

        RecordingProgress progress = new(report =>
        {
            if (report.Stage == ScanStage.Reconciling)
            {
                cancellationTokenSource.Cancel();
            }
        });

        var scanTask = service.ScanLibraryAsync(
            _directoryPath,
            _sourceId,
            metadataReader,
            progress: progress,
            cancellationToken: cancellationTokenSource.Token);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            async () => await scanTask);

        Assert.True(scanTask.IsCanceled);

        Assert.Equal(
            new[]
            {
            ScanStage.Discovering,
            ScanStage.Reconciling
            },
            progress.Reports.Select(report => report.Stage).ToArray());

        Assert.Equal(1, progress.Reports[^1].TotalFiles);

        Assert.Equal(0, metadataReader.ReadCount);

        MediaTrackRecord? persistedTrack =
            _trackRepository.GetById(missingTrack.Id);

        Assert.NotNull(persistedTrack);
        Assert.True(persistedTrack.IsAvailable);

        Assert.Null(_trackRepository.GetByFilePath(filePath));
        Assert.Single(_trackRepository.GetBySourceId(_sourceId));

        Assert.DoesNotContain(
            progress.Reports,
            report => report.Stage == ScanStage.Completed);
    }

    [Fact]
    public async Task ScanLibraryAsync_WhenCancelledDuringProcessing_PreservesCompletedWork()
    {
        MediaTrackRecord missingTrack = CreateMissingTrack();

        string[] filePaths =
        [
            CreateTestFile("Queen.mp3"),
            CreateTestFile("Muse.mp3"),
            CreateTestFile("Oasis.mp3")
        ];

        AsyncLibraryScanService service = CreateAsyncScanService();

        using CancellationTokenSource cancellationTokenSource = new();

        CancellingMetadataReader metadataReader =
            new(cancellationTokenSource, cancelOnRead: 2);

        RecordingProgress progress = new();

        var scanTask = service.ScanLibraryAsync(
            _directoryPath,
            _sourceId,
            metadataReader,
            progress: progress,
            cancellationToken: cancellationTokenSource.Token);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            async () => await scanTask);

        Assert.True(scanTask.IsCanceled);

        Assert.Equal(2, metadataReader.ReadCount);

        // Reconciliation completed before cancellation.
        MediaTrackRecord? missingTrackAfter =
            _trackRepository.GetById(missingTrack.Id);

        Assert.NotNull(missingTrackAfter);
        Assert.False(missingTrackAfter.IsAvailable);

        // Exactly one new track should have been persisted.
        MediaTrackRecord?[] scannedTracks = filePaths
            .Select(path => _trackRepository.GetByFilePath(path))
            .ToArray();

        Assert.Single(scannedTracks, track => track is not null);

        Assert.Equal(
            2,
            scannedTracks.Count(track => track is null));

        MediaTrackRecord completedTrack =
            scannedTracks.OfType<MediaTrackRecord>().Single();

        Assert.True(completedTrack.IsAvailable);
        Assert.NotNull(completedTrack.FileSize);
        Assert.NotNull(completedTrack.LastModifiedUtc);

        Assert.Equal(2, _trackRepository.GetBySourceId(_sourceId).Count);

        Assert.Equal(
            new[]
            {
            ScanStage.Discovering,
            ScanStage.Reconciling,
            ScanStage.Processing,
            ScanStage.Processing
            },
            progress.Reports.Select(report => report.Stage).ToArray());

        ScanProgress finalReport = progress.Reports[^1];

        Assert.Equal(1, finalReport.ProcessedFiles);
        Assert.Equal(3, finalReport.TotalFiles);
        Assert.Equal(completedTrack.FilePath, finalReport.CurrentFilePath);

        Assert.DoesNotContain(
            progress.Reports,
            report => report.Stage == ScanStage.Completed);
    }

    [Fact]
    public async Task ScanLibraryAsync_WhenCancelledAtCompleted_ReturnsSuccessfulResults()
    {
        string[] filePaths =
        [
            CreateTestFile("Queen.mp3"),
            CreateTestFile("Muse.mp3")
        ];

        AsyncLibraryScanService service = CreateAsyncScanService();

        CountingMetadataReader metadataReader = new();

        using CancellationTokenSource cancellationTokenSource = new();

        RecordingProgress progress = new(report =>
        {
            if (report.Stage == ScanStage.Completed)
            {
                cancellationTokenSource.Cancel();
            }
        });

        var scanTask = service.ScanLibraryAsync(
            _directoryPath,
            _sourceId,
            metadataReader,
            progress: progress,
            cancellationToken: cancellationTokenSource.Token);

        var (reconciliation, scan) = await scanTask;

        // Cancellation was requested, but too late to change the outcome.
        Assert.True(cancellationTokenSource.IsCancellationRequested);

        Assert.True(scanTask.IsCompletedSuccessfully);
        Assert.False(scanTask.IsCanceled);

        Assert.True(reconciliation.ScanCompletedSuccessfully);

        Assert.Equal(2, scan.Total);
        Assert.Equal(2, scan.Added);
        Assert.Equal(0, scan.Updated);
        Assert.Equal(0, scan.Skipped);
        Assert.Equal(0, scan.Failed);

        Assert.Equal(2, metadataReader.ReadCount);

        Assert.Equal(2, _trackRepository.GetBySourceId(_sourceId).Count);

        foreach (string filePath in filePaths)
        {
            Assert.NotNull(_trackRepository.GetByFilePath(filePath));
        }

        ScanProgress completedReport = Assert.Single(
            progress.Reports,
            report => report.Stage == ScanStage.Completed);

        Assert.Equal(2, completedReport.ProcessedFiles);
        Assert.Equal(2, completedReport.TotalFiles);
        Assert.Equal(100d, completedReport.PercentageComplete);

        Assert.Equal(ScanStage.Completed, progress.Reports[^1].Stage);
    }

    [Fact]
    public async Task ScanLibraryAsync_WhenRestartedAfterCancellation_ProcessesRemainingFiles()
    {
        string[] filePaths =
        [
            CreateTestFile("Queen.mp3"),
            CreateTestFile("Muse.mp3"),
            CreateTestFile("Oasis.mp3")
        ];

        AsyncLibraryScanService service = CreateAsyncScanService();

        using CancellationTokenSource cancellationTokenSource = new();

        CancellingMetadataReader cancellingReader =
            new(cancellationTokenSource, cancelOnRead: 2);

        RecordingProgress initialProgress = new();

        var initialTask = service.ScanLibraryAsync(
            _directoryPath,
            _sourceId,
            cancellingReader,
            progress: initialProgress,
            cancellationToken: cancellationTokenSource.Token);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            async () => await initialTask);

        Assert.True(initialTask.IsCanceled);
        Assert.Equal(2, cancellingReader.ReadCount);

        MediaTrackRecord originalTrack =
            Assert.Single(_trackRepository.GetBySourceId(_sourceId));

        Assert.DoesNotContain(
            initialProgress.Reports,
            report => report.Stage == ScanStage.Completed);

        // Restart the library scan using a fresh cancellation token.
        using CancellationTokenSource restartTokenSource = new();

        CountingMetadataReader restartReader = new();
        RecordingProgress restartProgress = new();

        var restartTask = service.ScanLibraryAsync(
            _directoryPath,
            _sourceId,
            restartReader,
            progress: restartProgress,
            cancellationToken: restartTokenSource.Token);

        var (reconciliation, scan) = await restartTask;

        Assert.True(restartTask.IsCompletedSuccessfully);

        Assert.True(reconciliation.ScanCompletedSuccessfully);

        // Previously completed work should be skipped.
        Assert.Equal(3, scan.Total);
        Assert.Equal(2, scan.Added);
        Assert.Equal(0, scan.Updated);
        Assert.Equal(1, scan.Skipped);
        Assert.Equal(0, scan.Failed);

        Assert.Equal(2, restartReader.ReadCount);

        Assert.Equal(3, _trackRepository.GetBySourceId(_sourceId).Count);

        // Verify the previously completed record remains unchanged.
        MediaTrackRecord? preservedTrack =
            _trackRepository.GetById(originalTrack.Id);

        Assert.NotNull(preservedTrack);

        Assert.Equal(originalTrack.FilePath, preservedTrack.FilePath);
        Assert.Equal(originalTrack.Title, preservedTrack.Title);
        Assert.Equal(originalTrack.Artist, preservedTrack.Artist);
        Assert.Equal(originalTrack.FileSize, preservedTrack.FileSize);
        Assert.Equal(
            originalTrack.LastModifiedUtc,
            preservedTrack.LastModifiedUtc);

        foreach (string filePath in filePaths)
        {
            Assert.NotNull(_trackRepository.GetByFilePath(filePath));
        }

        Assert.Equal(
            ScanStage.Discovering,
            restartProgress.Reports[0].Stage);

        ScanProgress completedReport = Assert.Single(
            restartProgress.Reports,
            report => report.Stage == ScanStage.Completed);

        Assert.Equal(3, completedReport.ProcessedFiles);
        Assert.Equal(100d, completedReport.PercentageComplete);

        Assert.Equal(
            ScanStage.Completed,
            restartProgress.Reports[^1].Stage);
    }

    private string CreateTestFile(string fileName)
    {
        string filePath = Path.Combine(
            _directoryPath,
            fileName);

        File.WriteAllText(filePath, "Simulated MP3 content");

        return filePath;
    }

    private MediaTrackRecord CreateMissingTrack()
    {
        string filePath = CreateTestFile("missing-track.mp3");

        CountingMetadataReader metadataReader = new();

        MediaScanResult? result = _incrementalScanService.ProcessFile(
            filePath,
            _sourceId,
            metadataReader);

        Assert.NotNull(result);
        Assert.True(result.IsSuccess);

        MediaTrackRecord? track =
            _trackRepository.GetByFilePath(filePath);

        Assert.NotNull(track);
        Assert.True(track.IsAvailable);

        // Remove the physical file but leave its database record.
        File.Delete(filePath);

        return track;
    }

    public void Dispose()
    {
        if (Directory.Exists(_directoryPath))
        {
            Directory.Delete(_directoryPath, recursive: true);
        }
    }

    private sealed class RecordingProgress : IProgress<ScanProgress>
    {
        private readonly Action<ScanProgress>? _onReport;

        public List<ScanProgress> Reports { get; } = [];

        public RecordingProgress(
            Action<ScanProgress>? onReport = null)
        {
            _onReport = onReport;
        }

        public void Report(ScanProgress value)
        {
            Reports.Add(value);

            _onReport?.Invoke(value);
        }
    }

    private sealed class CancellingMetadataReader : IMetadataReader
    {
        private readonly CancellationTokenSource _cancellationTokenSource;
        private readonly int _cancelOnRead;

        public int ReadCount { get; private set; }

        public CancellingMetadataReader(
            CancellationTokenSource cancellationTokenSource,
            int cancelOnRead = 1)
        {
            _cancellationTokenSource = cancellationTokenSource;
            _cancelOnRead = cancelOnRead;
        }

        public EmbeddedMetadata Read(string filePath)
        {
            ReadCount++;

            if (ReadCount == _cancelOnRead)
            {
                _cancellationTokenSource.Cancel();
            }

            return new EmbeddedMetadata
            {
                Title = "Test Track",
                Artist = "Test Artist"
            };
        }
    }

    private LibraryScanOrchestrationService CreateOrchestrationService(
        IKaraokeFileRepository karaokeFileRepository)
    {
        return new LibraryScanOrchestrationService(
            _trackRepository,
            new FileFingerprintProvider(),
            new LibraryReconciliationService(),
            new LibraryReconciliationPersistenceService(_connectionString),
            _incrementalScanService,
            karaokeFileRepository);
    }

    private sealed class CancellingKaraokeFileRepository : IKaraokeFileRepository
    {
        private readonly IKaraokeFileRepository _innerRepository;

        private readonly Action? _afterLookup;
        private readonly Action? _afterUpsert;
        private readonly Action? _afterDelete;

        public int LookupCount { get; private set; }
        public int UpsertCount { get; private set; }
        public int DeleteCount { get; private set; }

        public CancellingKaraokeFileRepository(
            IKaraokeFileRepository innerRepository,
            Action? afterLookup = null,
            Action? afterUpsert = null,
            Action? afterDelete = null)
        {
            _innerRepository = innerRepository;
            _afterLookup = afterLookup;
            _afterUpsert = afterUpsert;
            _afterDelete = afterDelete;
        }

        public string? GetByTrackId(long trackId)
        {
            string? result = _innerRepository.GetByTrackId(trackId);

            LookupCount++;

            _afterLookup?.Invoke();

            return result;
        }

        public void Upsert(long trackId, string cdgFilePath)
        {
            _innerRepository.Upsert(trackId, cdgFilePath);

            UpsertCount++;

            _afterUpsert?.Invoke();
        }

        public void Upsert(
            long trackId,
            string cdgFilePath,
            SqliteConnection connection,
            SqliteTransaction transaction)
        {
            _innerRepository.Upsert(
                trackId,
                cdgFilePath,
                connection,
                transaction);
        }

        public void DeleteByTrackId(long trackId)
        {
            _innerRepository.DeleteByTrackId(trackId);

            DeleteCount++;

            _afterDelete?.Invoke();
        }
    }

    private AsyncLibraryScanService CreateAsyncScanService()
    {
        return new AsyncLibraryScanService(
            new LibraryScannerService(),
            _service);
    }
}
