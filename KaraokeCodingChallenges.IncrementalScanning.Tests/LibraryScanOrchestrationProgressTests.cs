using KaraokeCodingChallenges.Configuration;
using KaraokeCodingChallenges.IncrementalScanning.Enums;
using KaraokeCodingChallenges.IncrementalScanning.Models;
using KaraokeCodingChallenges.IncrementalScanning.Services;
using KaraokeCodingChallenges.KaraokeFilePairing;
using KaraokeCodingChallenges.MediaLibraryDatabase;
using KaraokeCodingChallenges.MediaLibraryDatabase.Models;
using KaraokeCodingChallenges.MediaLibraryDatabase.Repositories;
using KaraokeCodingChallenges.MediaLibraryDatabase.Services;

namespace KaraokeCodingChallenges.IncrementalScanning.Tests;

public class LibraryScanOrchestrationProgressTests : IDisposable
{
    private readonly string _tempDirectory;
    private readonly LibrarySourceRepository _sourceRepository;
    private readonly LibraryScanOrchestrationService _service;

    public LibraryScanOrchestrationProgressTests()
    {
        _tempDirectory = Path.Combine(
            Path.GetTempPath(),
            $"orchestration-progress-{Guid.NewGuid():N}");

        Directory.CreateDirectory(_tempDirectory);

        string databasePath = Path.Combine(
            _tempDirectory,
            "library.db");

        string connectionString =
            $"Data Source={databasePath};Pooling=False";

        MediaLibraryDatabaseInitializer initializer =
            new(connectionString);

        initializer.Initialize();

        _sourceRepository = new(connectionString);

        MediaTrackRepository trackRepository =
            new(connectionString);

        FileFingerprintProvider fingerprintProvider = new();

        FileChangeDetector changeDetector = new();

        ScannedTrackPersistenceService persistenceService =
            new(trackRepository, connectionString);

        KaraokeFileRepository karaokeFileRepository =
            new(connectionString);

        KaraokeFilePairingService pairingService = new();

        KaraokeLibraryPersistenceService karaokePersistenceService =
            new(
                persistenceService,
                karaokeFileRepository,
                pairingService,
                connectionString);

        IncrementalScanService incrementalScanService = new(
            trackRepository,
            fingerprintProvider,
            changeDetector,
            persistenceService,
            karaokePersistenceService);

        LibraryReconciliationService reconciliationService = new();

        LibraryReconciliationPersistenceService
            reconciliationPersistenceService = new(connectionString);

        _service = new LibraryScanOrchestrationService(
            trackRepository,
            fingerprintProvider,
            reconciliationService,
            reconciliationPersistenceService,
            incrementalScanService,
            karaokeFileRepository);
    }

    private long CreateSource(LibrarySourceType sourceType)
    {
        return _sourceRepository.Add(new LibrarySourceRecord
        {
            Path = _tempDirectory,
            Type = sourceType,
            Enabled = true
        });
    }

    private string CreateFile(string fileName)
    {
        string filePath = Path.Combine(
            _tempDirectory,
            fileName);

        File.WriteAllText(filePath, "Simulated file content");

        return filePath;
    }

    [Fact]
    public void ProcessLibrary_ReportsExpectedStages_ForMusicLibrary()
    {
        long sourceId = CreateSource(LibrarySourceType.Music);

        string firstFile = CreateFile("Track1.mp3");
        string secondFile = CreateFile("Track2.mp3");

        CountingMetadataReader metadataReader = new();

        RecordingProgress<ScanProgress> progress = new();

        var result = _service.ProcessLibrary(
            sourceId,
            [firstFile, secondFile],
            discoveryCompletedSuccessfully: true,
            metadataReader,
            progress: progress);

        Assert.True(result.Reconciliation.ScanCompletedSuccessfully);
        Assert.Equal(2, result.Scan.Added);

        Assert.Collection(
            progress.Reports,
            report => AssertProgress(
                report, ScanStage.Reconciling, 2, 0, null, 0),
            report => AssertProgress(
                report, ScanStage.Processing, 2, 0, null, 0),
            report => AssertProgress(
                report, ScanStage.Processing, 2, 1, firstFile, 50),
            report => AssertProgress(
                report, ScanStage.Processing, 2, 2, secondFile, 100),
            report => AssertProgress(
                report, ScanStage.Completed, 2, 2, null, 100));
    }

    [Fact]
    public void ProcessLibrary_ReportsExpectedStages_ForKaraokeLibrary()
    {
        long sourceId = CreateSource(LibrarySourceType.Karaoke);

        string mp3Path = CreateFile("Queen.mp3");
        string cdgPath = CreateFile("Queen.cdg");

        CountingMetadataReader metadataReader = new();

        RecordingProgress<ScanProgress> progress = new();

        var result = _service.ProcessLibrary(
            sourceId,
            [mp3Path, cdgPath],
            discoveryCompletedSuccessfully: true,
            metadataReader,
            isKaraoke: true,
            progress: progress);

        Assert.True(result.Reconciliation.ScanCompletedSuccessfully);
        Assert.Equal(1, result.Scan.Total);
        Assert.Equal(1, result.Scan.Added);
        Assert.Equal(1, metadataReader.ReadCount);

        Assert.Collection(
            progress.Reports,
            report => AssertProgress(
                report, ScanStage.Reconciling, 1, 0, null, 0),
            report => AssertProgress(
                report, ScanStage.Processing, 1, 0, null, 0),
            report => AssertProgress(
                report, ScanStage.Processing, 1, 1, mp3Path, 100),
            report => AssertProgress(
                report, ScanStage.Synchronizing, 1, 1, null, 100),
            report => AssertProgress(
                report, ScanStage.Completed, 1, 1, null, 100));
    }

    [Fact]
    public void ProcessLibrary_ReportsCompletion_ForEmptyLibrary()
    {
        long sourceId = CreateSource(LibrarySourceType.Music);

        CountingMetadataReader metadataReader = new();

        RecordingProgress<ScanProgress> progress = new();

        var result = _service.ProcessLibrary(
            sourceId,
            [],
            discoveryCompletedSuccessfully: true,
            metadataReader,
            progress: progress);

        Assert.True(result.Reconciliation.ScanCompletedSuccessfully);
        Assert.Equal(0, result.Scan.Total);
        Assert.Equal(0, metadataReader.ReadCount);

        Assert.Collection(
            progress.Reports,
            report => AssertProgress(
                report, ScanStage.Reconciling, 0, 0, null, 0),
            report => AssertProgress(
                report, ScanStage.Processing, 0, 0, null, 0),
            report => AssertProgress(
                report, ScanStage.Completed, 0, 0, null, 100));
    }

    [Fact]
    public void ProcessLibrary_DoesNotReportProgress_WhenDiscoveryFails()
    {
        long sourceId = CreateSource(LibrarySourceType.Music);

        CountingMetadataReader metadataReader = new();

        RecordingProgress<ScanProgress> progress = new();

        Assert.Throws<InvalidOperationException>(() =>
            _service.ProcessLibrary(
                sourceId,
                [],
                discoveryCompletedSuccessfully: false,
                metadataReader,
                progress: progress));

        Assert.Empty(progress.Reports);
        Assert.Equal(0, metadataReader.ReadCount);
    }

    [Fact]
    public async Task ProcessLibraryAsync_ForwardsProgressReporter()
    {
        long sourceId = CreateSource(LibrarySourceType.Music);

        string filePath = CreateFile("Track1.mp3");

        CountingMetadataReader metadataReader = new();

        RecordingProgress<ScanProgress> progress = new();

        var result = await _service.ProcessLibraryAsync(
            sourceId,
            [filePath],
            discoveryCompletedSuccessfully: true,
            metadataReader,
            progress: progress);

        Assert.True(result.Reconciliation.ScanCompletedSuccessfully);
        Assert.Equal(1, result.Scan.Added);

        Assert.Collection(
            progress.Reports,
            report => AssertProgress(
                report, ScanStage.Reconciling, 1, 0, null, 0),
            report => AssertProgress(
                report, ScanStage.Processing, 1, 0, null, 0),
            report => AssertProgress(
                report, ScanStage.Processing, 1, 1, filePath, 100),
            report => AssertProgress(
                report, ScanStage.Completed, 1, 1, null, 100));
    }

    private static void AssertProgress(
        ScanProgress report,
        ScanStage expectedStage,
        int totalFiles,
        int processedFiles,
        string? currentFilePath,
        double percentageComplete)
    {
        Assert.Equal(expectedStage, report.Stage);
        Assert.Equal(totalFiles, report.TotalFiles);
        Assert.Equal(processedFiles, report.ProcessedFiles);
        Assert.Equal(currentFilePath, report.CurrentFilePath);

        Assert.Equal(
            percentageComplete,
            report.PercentageComplete,
            precision: 4);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDirectory))
        {
            Directory.Delete(_tempDirectory, recursive: true);
        }
    }
}
