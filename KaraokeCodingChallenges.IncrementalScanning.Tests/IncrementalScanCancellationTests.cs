using KaraokeCodingChallenges.Configuration;
using KaraokeCodingChallenges.IncrementalScanning.Enums;
using KaraokeCodingChallenges.IncrementalScanning.Models;
using KaraokeCodingChallenges.MediaLibraryDatabase;
using KaraokeCodingChallenges.MediaLibraryDatabase.Models;
using KaraokeCodingChallenges.MediaLibraryDatabase.Repositories;
using KaraokeCodingChallenges.MediaLibraryDatabase.Services;
using KaraokeCodingChallenges.MetadataReader;
using KaraokeCodingChallenges.ScanResult;

namespace KaraokeCodingChallenges.IncrementalScanning.Tests;

public class IncrementalScanCancellationTests : IDisposable
{
    private readonly string _directoryPath;
    private readonly long _sourceId;
    private readonly MediaTrackRepository _repository;
    private readonly IncrementalScanService _service;

    public IncrementalScanCancellationTests()
    {
        _directoryPath = Path.Combine(
            Path.GetTempPath(),
            $"incremental-cancellation-{Guid.NewGuid():N}");

        Directory.CreateDirectory(_directoryPath);

        string databasePath = Path.Combine(
            _directoryPath,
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
            Path = _directoryPath,
            Type = LibrarySourceType.Music,
            Enabled = true
        });

        _repository = new MediaTrackRepository(connectionString);

        FileFingerprintProvider fingerprintProvider = new();

        FileChangeDetector changeDetector = new();

        ScannedTrackPersistenceService persistenceService =
            new(_repository, connectionString);

        _service = new IncrementalScanService(
            _repository,
            fingerprintProvider,
            changeDetector,
            persistenceService);
    }

    [Fact]
    public void ProcessFile_WhenTokenAlreadyCancelled_DoesNotProcessFile()
    {
        string filePath = CreateTestFile("track.mp3");

        CountingMetadataReader metadataReader = new();

        using CancellationTokenSource cancellationTokenSource = new();

        cancellationTokenSource.Cancel();

        Assert.Throws<OperationCanceledException>(() =>
            _service.ProcessFile(
                filePath,
                _sourceId,
                metadataReader,
                cancellationToken: cancellationTokenSource.Token));

        Assert.Equal(0, metadataReader.ReadCount);
        Assert.Null(_repository.GetByFilePath(filePath));
    }

    [Fact]
    public void ProcessFile_WhenFileDoesNotExistAndTokenCancelled_ThrowsCancellationException()
    {
        string filePath = Path.Combine(
            _directoryPath,
            "missing.mp3");

        CountingMetadataReader metadataReader = new();

        using CancellationTokenSource cancellationTokenSource = new();

        cancellationTokenSource.Cancel();

        Assert.Throws<OperationCanceledException>(() =>
            _service.ProcessFile(
                filePath,
                _sourceId,
                metadataReader,
                cancellationToken: cancellationTokenSource.Token));

        Assert.Equal(0, metadataReader.ReadCount);
        Assert.Null(_repository.GetByFilePath(filePath));
    }

    [Fact]
    public void ProcessFile_WhenCancelledDuringMetadataExtraction_DoesNotPersistTrack()
    {
        string filePath = CreateTestFile("new-track.mp3");

        using CancellationTokenSource cancellationTokenSource = new();

        CancellingMetadataReader metadataReader =
            new(cancellationTokenSource);

        Assert.Throws<OperationCanceledException>(() =>
            _service.ProcessFile(
                filePath,
                _sourceId,
                metadataReader,
                cancellationToken: cancellationTokenSource.Token));

        Assert.Equal(1, metadataReader.ReadCount);
        Assert.True(cancellationTokenSource.IsCancellationRequested);
        Assert.Null(_repository.GetByFilePath(filePath));

        Assert.Equal(
            FileChangeStatus.New,
            _service.CheckFile(filePath));
    }

    [Fact]
    public void ProcessFile_WhenCancelledDuringRescan_PreservesExistingTrack()
    {
        string filePath = CreateTestFile("modified-track.mp3");

        CountingMetadataReader initialReader = new();

        // Perform the initial successful scan.
        MediaScanResult? initialResult = _service.ProcessFile(
            filePath,
            _sourceId,
            initialReader);

        Assert.NotNull(initialResult);
        Assert.True(initialResult.IsSuccess);

        MediaTrackRecord? originalTrack =
            _repository.GetByFilePath(filePath);

        Assert.NotNull(originalTrack);

        // Modify the file to trigger a rescan.
        File.WriteAllText(filePath, "Test - Modified");

        Assert.Equal(
            FileChangeStatus.Modified,
            _service.CheckFile(filePath));

        using CancellationTokenSource cancellationTokenSource = new();

        CancellingMetadataReader metadataReader =
            new(cancellationTokenSource);

        // Cancel during metadata extraction.
        Assert.Throws<OperationCanceledException>(() =>
            _service.ProcessFile(
                filePath,
                _sourceId,
                metadataReader,
                cancellationToken: cancellationTokenSource.Token));

        Assert.Equal(1, metadataReader.ReadCount);

        MediaTrackRecord? persistedTrack =
            _repository.GetByFilePath(filePath);

        Assert.NotNull(persistedTrack);

        // Verify the existing record remains unchanged.
        Assert.Equal(originalTrack.Id, persistedTrack.Id);
        Assert.Equal(originalTrack.SourceId, persistedTrack.SourceId);
        Assert.Equal(originalTrack.Title, persistedTrack.Title);
        Assert.Equal(originalTrack.Artist, persistedTrack.Artist);
        Assert.Equal(originalTrack.FileSize, persistedTrack.FileSize);
        Assert.Equal(originalTrack.LastModifiedUtc, persistedTrack.LastModifiedUtc);
        Assert.Equal(originalTrack.IsAvailable, persistedTrack.IsAvailable);

        // The file should still require scanning.
        Assert.Equal(
            FileChangeStatus.Modified,
            _service.CheckFile(filePath));
    }

    [Fact]
    public void ProcessFile_WhenTokenNotCancelled_PersistsTrack()
    {
        string filePath = CreateTestFile("track.mp3");

        CountingMetadataReader metadataReader = new();

        using CancellationTokenSource cancellationTokenSource = new();

        MediaScanResult? result = _service.ProcessFile(
            filePath,
            _sourceId,
            metadataReader,
            cancellationToken: cancellationTokenSource.Token);

        Assert.NotNull(result);
        Assert.True(result.IsSuccess);
        Assert.Equal(1, metadataReader.ReadCount);

        MediaTrackRecord? persistedTrack =
            _repository.GetByFilePath(filePath);

        Assert.NotNull(persistedTrack);
        Assert.Equal(_sourceId, persistedTrack.SourceId);
        Assert.Equal("Test Track", persistedTrack.Title);
        Assert.Equal("Test Artist", persistedTrack.Artist);
        Assert.NotNull(persistedTrack.FileSize);
        Assert.NotNull(persistedTrack.LastModifiedUtc);

        Assert.Equal(
            FileChangeStatus.Unchanged,
            _service.CheckFile(filePath));
    }

    [Fact]
    public void ProcessFiles_WhenTokenAlreadyCancelled_DoesNotProcessFiles()
    {
        string[] filePaths =
        [
            CreateTestFile("track1.mp3"),
            CreateTestFile("track2.mp3"),
            CreateTestFile("track3.mp3")
        ];

        CountingMetadataReader metadataReader = new();

        using CancellationTokenSource cancellationTokenSource = new();

        cancellationTokenSource.Cancel();

        Assert.Throws<OperationCanceledException>(() =>
            _service.ProcessFiles(
                filePaths,
                _sourceId,
                metadataReader,
                cancellationToken: cancellationTokenSource.Token));

        Assert.Equal(0, metadataReader.ReadCount);

        foreach (string filePath in filePaths)
        {
            Assert.Null(_repository.GetByFilePath(filePath));
        }
    }

    [Fact]
    public void ProcessFiles_WhenBatchIsEmptyAndTokenCancelled_ThrowsCancellationException()
    {
        string[] filePaths = [];

        CountingMetadataReader metadataReader = new();

        using CancellationTokenSource cancellationTokenSource = new();

        cancellationTokenSource.Cancel();

        Assert.Throws<OperationCanceledException>(() =>
            _service.ProcessFiles(
                filePaths,
                _sourceId,
                metadataReader,
                cancellationToken: cancellationTokenSource.Token));

        Assert.Equal(0, metadataReader.ReadCount);
        Assert.Empty(_repository.GetBySourceId(_sourceId));
    }

    [Fact]
    public void ProcessFiles_WhenCancelledDuringFirstFile_DoesNotPersistAnyTracks()
    {
        string[] filePaths =
        [
            CreateTestFile("track1.mp3"),
            CreateTestFile("track2.mp3"),
            CreateTestFile("track3.mp3")
        ];

        using CancellationTokenSource cancellationTokenSource = new();

        CancellingMetadataReader metadataReader =
            new(cancellationTokenSource, cancelOnRead: 1);

        Assert.Throws<OperationCanceledException>(() =>
            _service.ProcessFiles(
                filePaths,
                _sourceId,
                metadataReader,
                cancellationToken: cancellationTokenSource.Token));

        Assert.Equal(1, metadataReader.ReadCount);
        Assert.True(cancellationTokenSource.IsCancellationRequested);

        Assert.Empty(_repository.GetBySourceId(_sourceId));

        foreach (string filePath in filePaths)
        {
            Assert.Equal(
                FileChangeStatus.New,
                _service.CheckFile(filePath));
        }
    }

    [Fact]
    public void ProcessFiles_WhenCancelledDuringSecondFile_PreservesCompletedTrack()
    {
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

        Assert.Throws<OperationCanceledException>(() =>
            _service.ProcessFiles(
                filePaths,
                _sourceId,
                metadataReader,
                cancellationToken: cancellationTokenSource.Token));

        Assert.Equal(2, metadataReader.ReadCount);

        // The first file completed successfully.
        MediaTrackRecord? firstTrack =
            _repository.GetByFilePath(firstFilePath);

        Assert.NotNull(firstTrack);
        Assert.NotNull(firstTrack.FileSize);
        Assert.NotNull(firstTrack.LastModifiedUtc);

        // The second file was cancelled before persistence.
        Assert.Null(_repository.GetByFilePath(secondFilePath));

        // The third file should never have been processed.
        Assert.Null(_repository.GetByFilePath(thirdFilePath));

        Assert.Single(_repository.GetBySourceId(_sourceId));

        Assert.Equal(
            FileChangeStatus.Unchanged,
            _service.CheckFile(firstFilePath));

        Assert.Equal(
            FileChangeStatus.New,
            _service.CheckFile(secondFilePath));

        Assert.Equal(
            FileChangeStatus.New,
            _service.CheckFile(thirdFilePath));
    }

    [Fact]
    public void ProcessFiles_WhenRestartedAfterCancellation_ProcessesRemainingFiles()
    {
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

        CancellingMetadataReader cancellingReader =
            new(cancellationTokenSource, cancelOnRead: 2);

        // Initial scan is cancelled during the second file.
        Assert.Throws<OperationCanceledException>(() =>
            _service.ProcessFiles(
                filePaths,
                _sourceId,
                cancellingReader,
                cancellationToken: cancellationTokenSource.Token));

        MediaTrackRecord? originalTrack =
            _repository.GetByFilePath(firstFilePath);

        Assert.NotNull(originalTrack);
        Assert.Single(_repository.GetBySourceId(_sourceId));

        // Start a new scan using a fresh cancellation token.
        using CancellationTokenSource restartTokenSource = new();

        CountingMetadataReader restartReader = new();

        IncrementalScanSummary summary = _service.ProcessFiles(
            filePaths,
            _sourceId,
            restartReader,
            cancellationToken: restartTokenSource.Token);

        // Only the two outstanding files should be scanned.
        Assert.Equal(3, summary.Total);
        Assert.Equal(2, summary.Added);
        Assert.Equal(0, summary.Updated);
        Assert.Equal(1, summary.Skipped);
        Assert.Equal(0, summary.Failed);

        Assert.Equal(2, restartReader.ReadCount);
        Assert.Equal(3, _repository.GetBySourceId(_sourceId).Count);

        MediaTrackRecord? preservedTrack =
            _repository.GetByFilePath(firstFilePath);

        Assert.NotNull(preservedTrack);
        Assert.Equal(originalTrack.Id, preservedTrack.Id);
        Assert.Equal(originalTrack.Title, preservedTrack.Title);
        Assert.Equal(originalTrack.FileSize, preservedTrack.FileSize);
        Assert.Equal(
            originalTrack.LastModifiedUtc,
            preservedTrack.LastModifiedUtc);

        foreach (string filePath in filePaths)
        {
            Assert.NotNull(_repository.GetByFilePath(filePath));

            Assert.Equal(
                FileChangeStatus.Unchanged,
                _service.CheckFile(filePath));
        }
    }

    [Fact]
    public void ProcessFiles_WhenTokenNotCancelled_ProcessesAllFiles()
    {
        string[] filePaths =
        [
            CreateTestFile("track1.mp3"),
            CreateTestFile("track2.mp3"),
            CreateTestFile("track3.mp3")
        ];

        CountingMetadataReader metadataReader = new();

        using CancellationTokenSource cancellationTokenSource = new();

        IncrementalScanSummary summary = _service.ProcessFiles(
            filePaths,
            _sourceId,
            metadataReader,
            cancellationToken: cancellationTokenSource.Token);

        Assert.Equal(3, summary.Total);
        Assert.Equal(3, summary.Added);
        Assert.Equal(0, summary.Updated);
        Assert.Equal(0, summary.Skipped);
        Assert.Equal(0, summary.Failed);

        Assert.Equal(3, metadataReader.ReadCount);
        Assert.Equal(3, _repository.GetBySourceId(_sourceId).Count);

        foreach (string filePath in filePaths)
        {
            MediaTrackRecord? track =
                _repository.GetByFilePath(filePath);

            Assert.NotNull(track);
            Assert.NotNull(track.FileSize);
            Assert.NotNull(track.LastModifiedUtc);
        }
    }

    [Fact]
    public void ProcessFiles_WhenTokenAlreadyCancelled_DoesNotReportProgress()
    {
        string[] filePaths =
        [
            CreateTestFile("track1.mp3"),
            CreateTestFile("track2.mp3")
        ];

        CountingMetadataReader metadataReader = new();

        RecordingProgress progress = new();

        using CancellationTokenSource cancellationTokenSource = new();

        cancellationTokenSource.Cancel();

        Assert.Throws<OperationCanceledException>(() =>
            _service.ProcessFiles(
                filePaths,
                _sourceId,
                metadataReader,
                progress: progress,
                cancellationToken: cancellationTokenSource.Token));

        Assert.Empty(progress.Reports);
        Assert.Equal(0, metadataReader.ReadCount);
        Assert.Empty(_repository.GetBySourceId(_sourceId));
    }

    [Fact]
    public void ProcessFiles_WhenCancelledDuringFirstFile_DoesNotIncrementProgress()
    {
        string[] filePaths =
        [
            CreateTestFile("track1.mp3"),
            CreateTestFile("track2.mp3"),
            CreateTestFile("track3.mp3")
        ];

        using CancellationTokenSource cancellationTokenSource = new();

        CancellingMetadataReader metadataReader =
            new(cancellationTokenSource, cancelOnRead: 1);

        RecordingProgress progress = new();

        Assert.Throws<OperationCanceledException>(() =>
            _service.ProcessFiles(
                filePaths,
                _sourceId,
                metadataReader,
                progress: progress,
                cancellationToken: cancellationTokenSource.Token));

        ScanProgress initialReport = Assert.Single(progress.Reports);

        Assert.Equal(ScanStage.Processing, initialReport.Stage);
        Assert.Equal(3, initialReport.TotalFiles);
        Assert.Equal(0, initialReport.ProcessedFiles);
        Assert.Equal(0d, initialReport.PercentageComplete);
        Assert.Null(initialReport.CurrentFilePath);

        Assert.Equal(1, metadataReader.ReadCount);
        Assert.Empty(_repository.GetBySourceId(_sourceId));
    }

    [Fact]
    public void ProcessFiles_WhenCancelledDuringSecondFile_ReportsOnlyCompletedFile()
    {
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
            _service.ProcessFiles(
                filePaths,
                _sourceId,
                metadataReader,
                progress: progress,
                cancellationToken: cancellationTokenSource.Token));

        Assert.Equal(2, progress.Reports.Count);

        ScanProgress initialReport = progress.Reports[0];
        ScanProgress completedReport = progress.Reports[1];

        Assert.Equal(0, initialReport.ProcessedFiles);

        Assert.Equal(ScanStage.Processing, completedReport.Stage);
        Assert.Equal(3, completedReport.TotalFiles);
        Assert.Equal(1, completedReport.ProcessedFiles);
        Assert.Equal(firstFilePath, completedReport.CurrentFilePath);

        Assert.Equal(
            100d / 3,
            completedReport.PercentageComplete,
            precision: 2);

        Assert.DoesNotContain(
            progress.Reports,
            report => report.CurrentFilePath == secondFilePath);

        Assert.DoesNotContain(
            progress.Reports,
            report => report.CurrentFilePath == thirdFilePath);

        Assert.Equal(2, metadataReader.ReadCount);
        Assert.Single(_repository.GetBySourceId(_sourceId));
    }

    [Fact]
    public void ProcessFiles_WhenCancelledByProgressCallback_StopsBeforeNextFile()
    {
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

        CountingMetadataReader metadataReader = new();

        RecordingProgress progress = new(report =>
        {
            if (report.ProcessedFiles == 1)
            {
                cancellationTokenSource.Cancel();
            }
        });

        Assert.Throws<OperationCanceledException>(() =>
            _service.ProcessFiles(
                filePaths,
                _sourceId,
                metadataReader,
                progress: progress,
                cancellationToken: cancellationTokenSource.Token));

        Assert.True(cancellationTokenSource.IsCancellationRequested);

        Assert.Equal(1, metadataReader.ReadCount);
        Assert.Equal(2, progress.Reports.Count);

        Assert.Equal(1, progress.Reports[^1].ProcessedFiles);
        Assert.Equal(firstFilePath, progress.Reports[^1].CurrentFilePath);

        Assert.NotNull(_repository.GetByFilePath(firstFilePath));
        Assert.Null(_repository.GetByFilePath(secondFilePath));
        Assert.Null(_repository.GetByFilePath(thirdFilePath));

        Assert.Single(_repository.GetBySourceId(_sourceId));
    }

    [Fact]
    public void ProcessFiles_WhenCancelledAfterFinalFile_PropagatesCancellation()
    {
        string[] filePaths =
        [
            CreateTestFile("track1.mp3"),
            CreateTestFile("track2.mp3"),
            CreateTestFile("track3.mp3")
        ];

        using CancellationTokenSource cancellationTokenSource = new();

        CountingMetadataReader metadataReader = new();

        RecordingProgress progress = new(report =>
        {
            if (report.ProcessedFiles == filePaths.Length)
            {
                cancellationTokenSource.Cancel();
            }
        });

        Assert.Throws<OperationCanceledException>(() =>
            _service.ProcessFiles(
                filePaths,
                _sourceId,
                metadataReader,
                progress: progress,
                cancellationToken: cancellationTokenSource.Token));

        Assert.True(cancellationTokenSource.IsCancellationRequested);

        Assert.Equal(3, metadataReader.ReadCount);
        Assert.Equal(4, progress.Reports.Count);

        ScanProgress finalReport = progress.Reports[^1];

        Assert.Equal(ScanStage.Processing, finalReport.Stage);
        Assert.Equal(3, finalReport.ProcessedFiles);
        Assert.Equal(100d, finalReport.PercentageComplete);

        Assert.Equal(3, _repository.GetBySourceId(_sourceId).Count);

        Assert.DoesNotContain(
            progress.Reports,
            report => report.Stage == ScanStage.Completed);

        foreach (string filePath in filePaths)
        {
            Assert.NotNull(_repository.GetByFilePath(filePath));
        }
    }

    [Fact]
    public void ProcessFiles_WhenTokenNotCancelled_ReportsAllProcessingProgress()
    {
        string[] filePaths =
        [
            CreateTestFile("track1.mp3"),
            CreateTestFile("track2.mp3"),
            CreateTestFile("track3.mp3")
        ];

        using CancellationTokenSource cancellationTokenSource = new();

        CountingMetadataReader metadataReader = new();

        RecordingProgress progress = new();

        IncrementalScanSummary summary = _service.ProcessFiles(
            filePaths,
            _sourceId,
            metadataReader,
            progress: progress,
            cancellationToken: cancellationTokenSource.Token);

        Assert.Equal(3, summary.Total);
        Assert.Equal(3, summary.Added);
        Assert.Equal(0, summary.Failed);

        Assert.Equal(4, progress.Reports.Count);

        Assert.Equal(
            new[] { 0, 1, 2, 3 },
            progress.Reports.Select(report => report.ProcessedFiles).ToArray());

        Assert.All(progress.Reports, report =>
        {
            Assert.Equal(ScanStage.Processing, report.Stage);
            Assert.Equal(3, report.TotalFiles);
        });

        Assert.Null(progress.Reports[0].CurrentFilePath);

        for (int i = 0; i < filePaths.Length; i++)
        {
            Assert.Equal(
                filePaths[i],
                progress.Reports[i + 1].CurrentFilePath);
        }

        Assert.Equal(0d, progress.Reports[0].PercentageComplete);

        Assert.Equal(
            100d / 3,
            progress.Reports[1].PercentageComplete,
            precision: 2);

        Assert.Equal(
            200d / 3,
            progress.Reports[2].PercentageComplete,
            precision: 2);

        Assert.Equal(100d, progress.Reports[3].PercentageComplete);

        Assert.Equal(3, metadataReader.ReadCount);
    }

    private string CreateTestFile(string fileName)
    {
        string filePath = Path.Combine(
            _directoryPath,
            fileName);

        File.WriteAllText(filePath, "Test");

        return filePath;
    }

    public void Dispose()
    {
        if (Directory.Exists(_directoryPath))
        {
            Directory.Delete(_directoryPath, recursive: true);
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
                Title = "Cancelled Track",
                Artist = "Cancelled Artist"
            };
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
}
