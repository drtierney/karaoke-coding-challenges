using KaraokeCodingChallenges.Configuration;
using KaraokeCodingChallenges.IncrementalScanning.Enums;
using KaraokeCodingChallenges.IncrementalScanning.Models;
using KaraokeCodingChallenges.IncrementalScanning.Services;
using KaraokeCodingChallenges.KaraokeFilePairing;
using KaraokeCodingChallenges.LibraryScanner;
using KaraokeCodingChallenges.MediaLibraryDatabase;
using KaraokeCodingChallenges.MediaLibraryDatabase.Models;
using KaraokeCodingChallenges.MediaLibraryDatabase.Repositories;
using KaraokeCodingChallenges.MediaLibraryDatabase.Services;

namespace KaraokeCodingChallenges.IncrementalScanning.Tests;

public class AsyncLibraryScanProgressTests : IDisposable
{
    private readonly string _tempDirectory;
    private readonly string _libraryDirectory;
    private readonly AsyncLibraryScanService _service;
    private readonly long _sourceId;

    public AsyncLibraryScanProgressTests()
    {
        _tempDirectory = Path.Combine(
            Path.GetTempPath(),
            $"async-scan-progress-{Guid.NewGuid():N}");

        _libraryDirectory = Path.Combine(
            _tempDirectory,
            "Music");

        Directory.CreateDirectory(_libraryDirectory);

        string databasePath = Path.Combine(
            _tempDirectory,
            "library.db");

        string connectionString =
            $"Data Source={databasePath};Pooling=False";

        MediaLibraryDatabaseInitializer initializer =
            new(connectionString);

        initializer.Initialize();

        LibrarySourceRepository sourceRepository =
            new(connectionString);

        _sourceId = sourceRepository.Add(new LibrarySourceRecord
        {
            Path = _libraryDirectory,
            Type = LibrarySourceType.Music,
            Enabled = true
        });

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

        LibraryScanOrchestrationService orchestrationService = new(
            trackRepository,
            fingerprintProvider,
            reconciliationService,
            reconciliationPersistenceService,
            incrementalScanService,
            karaokeFileRepository);

        LibraryScannerService scanner = new();

        _service = new AsyncLibraryScanService(
            scanner,
            orchestrationService);
    }

    private string CreateFile(string fileName)
    {
        string filePath = Path.Combine(
            _libraryDirectory,
            fileName);

        File.WriteAllText(filePath, "Simulated audio content");

        return filePath;
    }

    [Fact]
    public async Task ScanLibraryAsync_ReportsCompleteProgressSequence()
    {
        string firstFile = CreateFile("Track1.mp3");
        string secondFile = CreateFile("Track2.mp3");

        CountingMetadataReader metadataReader = new();

        RecordingProgress<ScanProgress> progress = new();

        var result = await _service.ScanLibraryAsync(
            _libraryDirectory,
            _sourceId,
            metadataReader,
            progress: progress);

        Assert.True(result.Reconciliation.ScanCompletedSuccessfully);
        Assert.Equal(2, result.Scan.Total);
        Assert.Equal(2, result.Scan.Added);
        Assert.Equal(2, metadataReader.ReadCount);

        Assert.Collection(
            progress.Reports,
            report => AssertProgress(
                report, ScanStage.Discovering, 0, 0, 0),
            report => AssertProgress(
                report, ScanStage.Reconciling, 2, 0, 0),
            report => AssertProgress(
                report, ScanStage.Processing, 2, 0, 0),
            report => AssertProgress(
                report, ScanStage.Processing, 2, 1, 50),
            report => AssertProgress(
                report, ScanStage.Processing, 2, 2, 100),
            report => AssertProgress(
                report, ScanStage.Completed, 2, 2, 100));

        // Filesystem discovery order is not guaranteed.
        string?[] reportedPaths = progress.Reports
            .Where(report => report.CurrentFilePath is not null)
            .Select(report => report.CurrentFilePath)
            .ToArray();

        Assert.Equal(2, reportedPaths.Length);
        Assert.Contains(firstFile, reportedPaths);
        Assert.Contains(secondFile, reportedPaths);

        Assert.Null(progress.Reports[0].CurrentFilePath);
        Assert.Null(progress.Reports[1].CurrentFilePath);
        Assert.Null(progress.Reports[2].CurrentFilePath);
        Assert.Null(progress.Reports[^1].CurrentFilePath);
    }

    [Fact]
    public async Task ScanLibraryAsync_ReportsProgress_ForUnchangedFiles()
    {
        string filePath = CreateFile("Track1.mp3");

        CountingMetadataReader metadataReader = new();

        // Initial scan persists the track and its fingerprint.
        await _service.ScanLibraryAsync(
            _libraryDirectory,
            _sourceId,
            metadataReader);

        RecordingProgress<ScanProgress> progress = new();

        // The second scan should skip the unchanged track.
        var result = await _service.ScanLibraryAsync(
            _libraryDirectory,
            _sourceId,
            metadataReader,
            progress: progress);

        Assert.Equal(1, result.Scan.Total);
        Assert.Equal(1, result.Scan.Skipped);
        Assert.Equal(0, result.Scan.Added);
        Assert.Equal(0, result.Scan.Updated);
        Assert.Equal(0, result.Scan.Failed);

        Assert.Equal(1, metadataReader.ReadCount);

        Assert.Collection(
            progress.Reports,
            report => AssertProgress(
                report, ScanStage.Discovering, 0, 0, 0),
            report => AssertProgress(
                report, ScanStage.Reconciling, 1, 0, 0),
            report => AssertProgress(
                report, ScanStage.Processing, 1, 0, 0),
            report => AssertProgress(
                report, ScanStage.Processing, 1, 1, 100),
            report => AssertProgress(
                report, ScanStage.Completed, 1, 1, 100));

        Assert.Equal(
            filePath,
            progress.Reports[3].CurrentFilePath);
    }

    [Fact]
    public async Task ScanLibraryAsync_ReportsCompletion_ForEmptyLibrary()
    {
        CountingMetadataReader metadataReader = new();

        RecordingProgress<ScanProgress> progress = new();

        var result = await _service.ScanLibraryAsync(
            _libraryDirectory,
            _sourceId,
            metadataReader,
            progress: progress);

        Assert.True(result.Reconciliation.ScanCompletedSuccessfully);
        Assert.Equal(0, result.Scan.Total);
        Assert.Equal(0, metadataReader.ReadCount);

        Assert.Collection(
            progress.Reports,
            report => AssertProgress(
                report, ScanStage.Discovering, 0, 0, 0),
            report => AssertProgress(
                report, ScanStage.Reconciling, 0, 0, 0),
            report => AssertProgress(
                report, ScanStage.Processing, 0, 0, 0),
            report => AssertProgress(
                report, ScanStage.Completed, 0, 0, 100));

        Assert.All(
            progress.Reports,
            report => Assert.Null(report.CurrentFilePath));
    }

    [Fact]
    public async Task ScanLibraryAsync_DoesNotReportProgress_WhenDirectoryDoesNotExist()
    {
        string missingDirectory = Path.Combine(
            _tempDirectory,
            "MissingLibrary");

        CountingMetadataReader metadataReader = new();

        RecordingProgress<ScanProgress> progress = new();

        await Assert.ThrowsAsync<DirectoryNotFoundException>(() =>
            _service.ScanLibraryAsync(
                missingDirectory,
                _sourceId,
                metadataReader,
                progress: progress));

        Assert.Empty(progress.Reports);
        Assert.Equal(0, metadataReader.ReadCount);
    }

    [Fact]
    public async Task ScanLibraryAsync_Succeeds_WhenProgressReporterIsNotProvided()
    {
        CreateFile("Track1.mp3");

        CountingMetadataReader metadataReader = new();

        var result = await _service.ScanLibraryAsync(
            _libraryDirectory,
            _sourceId,
            metadataReader);

        Assert.True(result.Reconciliation.ScanCompletedSuccessfully);
        Assert.Equal(1, result.Scan.Total);
        Assert.Equal(1, result.Scan.Added);
        Assert.Equal(0, result.Scan.Failed);
        Assert.Equal(1, metadataReader.ReadCount);
    }

    private static void AssertProgress(
        ScanProgress report,
        ScanStage expectedStage,
        int totalFiles,
        int processedFiles,
        double percentageComplete)
    {
        Assert.Equal(expectedStage, report.Stage);
        Assert.Equal(totalFiles, report.TotalFiles);
        Assert.Equal(processedFiles, report.ProcessedFiles);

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
