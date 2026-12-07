using KaraokeCodingChallenges.Configuration;
using KaraokeCodingChallenges.IncrementalScanning.Enums;
using KaraokeCodingChallenges.IncrementalScanning.Models;
using KaraokeCodingChallenges.MediaLibraryDatabase;
using KaraokeCodingChallenges.MediaLibraryDatabase.Models;
using KaraokeCodingChallenges.MediaLibraryDatabase.Repositories;
using KaraokeCodingChallenges.MediaLibraryDatabase.Services;

namespace KaraokeCodingChallenges.IncrementalScanning.Tests;

public class IncrementalScanProgressTests : IDisposable
{
    private readonly string _tempDirectory;
    private readonly IncrementalScanService _service;
    private readonly long _sourceId;

    public IncrementalScanProgressTests()
    {
        _tempDirectory = Path.Combine(
            Path.GetTempPath(),
            $"scan-progress-{Guid.NewGuid():N}");

        Directory.CreateDirectory(_tempDirectory);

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
            Path = _tempDirectory,
            Type = LibrarySourceType.Music,
            Enabled = true
        });

        MediaTrackRepository repository = new(connectionString);

        FileFingerprintProvider fingerprintProvider = new();

        FileChangeDetector changeDetector = new();

        ScannedTrackPersistenceService persistenceService =
            new(repository, connectionString);

        _service = new IncrementalScanService(
            repository,
            fingerprintProvider,
            changeDetector,
            persistenceService);
    }

    private string CreateFile(string fileName)
    {
        string filePath = Path.Combine(
            _tempDirectory,
            fileName);

        File.WriteAllText(filePath, "Test audio content");

        return filePath;
    }

    [Fact]
    public void ProcessFiles_ReportsProgress_ForNewFiles()
    {
        string firstFile = CreateFile("Track1.mp3");
        string secondFile = CreateFile("Track2.mp3");

        CountingMetadataReader metadataReader = new();

        RecordingProgress<ScanProgress> progress = new();

        IncrementalScanSummary summary = _service.ProcessFiles(
            [firstFile, secondFile],
            _sourceId,
            metadataReader,
            progress: progress);

        Assert.Equal(2, summary.Added);
        Assert.Equal(2, metadataReader.ReadCount);

        Assert.Collection(
            progress.Reports,
            report => AssertProgress(report, 2, 0, null, 0),
            report => AssertProgress(report, 2, 1, firstFile, 50),
            report => AssertProgress(report, 2, 2, secondFile, 100));
    }

    [Fact]
    public void ProcessFiles_ReportsProgress_ForUnchangedFiles()
    {
        string firstFile = CreateFile("Track1.mp3");
        string secondFile = CreateFile("Track2.mp3");

        CountingMetadataReader metadataReader = new();

        // Initial scan persists both files and their fingerprints.
        _service.ProcessFiles(
            [firstFile, secondFile],
            _sourceId,
            metadataReader);

        RecordingProgress<ScanProgress> progress = new();

        // Second scan should skip both unchanged files.
        IncrementalScanSummary summary = _service.ProcessFiles(
            [firstFile, secondFile],
            _sourceId,
            metadataReader,
            progress: progress);

        Assert.Equal(2, summary.Total);
        Assert.Equal(2, summary.Skipped);
        Assert.Equal(0, summary.Added);
        Assert.Equal(0, summary.Updated);
        Assert.Equal(0, summary.Failed);

        // Metadata should only have been read during the first scan.
        Assert.Equal(2, metadataReader.ReadCount);

        Assert.Collection(
            progress.Reports,
            report => AssertProgress(report, 2, 0, null, 0),
            report => AssertProgress(report, 2, 1, firstFile, 50),
            report => AssertProgress(report, 2, 2, secondFile, 100));
    }

    [Fact]
    public void ProcessFiles_ReportsProgress_WhenMetadataExtractionFails()
    {
        string filePath = CreateFile("FailedTrack.mp3");

        FailingMetadataReader metadataReader = new();

        RecordingProgress<ScanProgress> progress = new();

        IncrementalScanSummary summary = _service.ProcessFiles(
            [filePath],
            _sourceId,
            metadataReader,
            progress: progress);

        Assert.Equal(1, summary.Total);
        Assert.Equal(1, summary.Failed);
        Assert.Equal(0, summary.Added);
        Assert.Equal(1, metadataReader.ReadCount);

        Assert.Collection(
            progress.Reports,
            report => AssertProgress(report, 1, 0, null, 0),
            report => AssertProgress(report, 1, 1, filePath, 100));
    }

    [Fact]
    public void ProcessFiles_ReportsProgress_WhenFileDoesNotExist()
    {
        string missingFile = Path.Combine(
            _tempDirectory,
            "MissingTrack.mp3");

        string existingFile = CreateFile("ExistingTrack.mp3");

        CountingMetadataReader metadataReader = new();

        RecordingProgress<ScanProgress> progress = new();

        IncrementalScanSummary summary = _service.ProcessFiles(
            [missingFile, existingFile],
            _sourceId,
            metadataReader,
            progress: progress);

        Assert.Equal(2, summary.Total);
        Assert.Equal(1, summary.Failed);
        Assert.Equal(1, summary.Added);
        Assert.Equal(1, metadataReader.ReadCount);

        Assert.Collection(
            progress.Reports,
            report => AssertProgress(report, 2, 0, null, 0),
            report => AssertProgress(report, 2, 1, missingFile, 50),
            report => AssertProgress(report, 2, 2, existingFile, 100));
    }

    [Fact]
    public void ProcessFiles_ReportsInitialProgress_WhenCollectionIsEmpty()
    {
        CountingMetadataReader metadataReader = new();

        RecordingProgress<ScanProgress> progress = new();

        IncrementalScanSummary summary = _service.ProcessFiles(
            [],
            _sourceId,
            metadataReader,
            progress: progress);

        Assert.Equal(0, summary.Total);
        Assert.Equal(0, metadataReader.ReadCount);

        ScanProgress report = Assert.Single(progress.Reports);

        AssertProgress(report, 0, 0, null, 0);
    }

    private static void AssertProgress(
        ScanProgress report,
        int totalFiles,
        int processedFiles,
        string? currentFilePath,
        double percentageComplete)
    {
        Assert.Equal(ScanStage.Processing, report.Stage);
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
