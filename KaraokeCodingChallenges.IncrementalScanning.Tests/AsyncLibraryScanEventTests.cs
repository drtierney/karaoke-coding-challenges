using KaraokeCodingChallenges.Configuration;
using KaraokeCodingChallenges.IncrementalScanning.Enums;
using KaraokeCodingChallenges.IncrementalScanning.Events;
using KaraokeCodingChallenges.IncrementalScanning.Models;
using KaraokeCodingChallenges.IncrementalScanning.Services;
using KaraokeCodingChallenges.KaraokeFilePairing;
using KaraokeCodingChallenges.LibraryScanner;
using KaraokeCodingChallenges.MediaLibraryDatabase;
using KaraokeCodingChallenges.MediaLibraryDatabase.Models;
using KaraokeCodingChallenges.MediaLibraryDatabase.Repositories;
using KaraokeCodingChallenges.MediaLibraryDatabase.Services;

namespace KaraokeCodingChallenges.IncrementalScanning.Tests;

public class AsyncLibraryScanEventTests : IDisposable
{
    private readonly string _tempDirectory;
    private readonly string _libraryDirectory;
    private readonly AsyncLibraryScanService _service;
    private readonly LibrarySourceRepository _sourceRepository;
    private readonly MediaTrackRepository _trackRepository;
    private readonly long _sourceId;

    public AsyncLibraryScanEventTests()
    {
        _tempDirectory = Path.Combine(
            Path.GetTempPath(),
            $"async-scan-events-{Guid.NewGuid():N}");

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

        _sourceRepository = new(connectionString);

        _sourceId = _sourceRepository.Add(new LibrarySourceRecord
        {
            Path = _libraryDirectory,
            Type = LibrarySourceType.Music,
            Enabled = true
        });

        _trackRepository = new(connectionString);

        FileFingerprintProvider fingerprintProvider = new();

        FileChangeDetector changeDetector = new();

        ScannedTrackPersistenceService persistenceService =
            new(_trackRepository, connectionString);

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
            _trackRepository,
            fingerprintProvider,
            changeDetector,
            persistenceService,
            karaokePersistenceService);

        LibraryReconciliationService reconciliationService = new();

        LibraryReconciliationPersistenceService
            reconciliationPersistenceService = new(connectionString);

        LibraryScanOrchestrationService orchestrationService = new(
            _trackRepository,
            fingerprintProvider,
            reconciliationService,
            reconciliationPersistenceService,
            incrementalScanService,
            karaokeFileRepository);

        _service = new AsyncLibraryScanService(
            new LibraryScannerService(),
            orchestrationService);
    }

    [Fact]
    public async Task ScanLibraryAsync_WhenSuccessful_RaisesStartedAndCompletedEvents()
    {
        // Arrange
        string filePath = CreateFile("Track1.mp3");

        CountingMetadataReader metadataReader = new();

        List<string> receivedEvents = RecordLifecycleEvents();

        // Act
        var result = await _service.ScanLibraryAsync(
            _libraryDirectory,
            _sourceId,
            metadataReader);

        // Assert
        Assert.Equal(
            new[] { "Started", "Completed" },
            receivedEvents);

        Assert.True(result.Reconciliation.ScanCompletedSuccessfully);
        Assert.Equal(1, result.Scan.Total);
        Assert.Equal(1, result.Scan.Added);
        Assert.Equal(0, result.Scan.Failed);
        Assert.Equal(1, metadataReader.ReadCount);

        MediaTrackRecord storedTrack = Assert.Single(
            _trackRepository.GetBySourceId(_sourceId));

        Assert.Equal(filePath, storedTrack.FilePath);
        Assert.True(storedTrack.IsAvailable);
    }

    [Fact]
    public async Task ScanLibraryAsync_WhenLibraryIsEmpty_RaisesStartedAndCompletedEvents()
    {
        // Arrange
        CountingMetadataReader metadataReader = new();

        List<string> receivedEvents = RecordLifecycleEvents();

        // Act
        var result = await _service.ScanLibraryAsync(
            _libraryDirectory,
            _sourceId,
            metadataReader);

        // Assert
        Assert.Equal(
            new[] { "Started", "Completed" },
            receivedEvents);

        Assert.True(result.Reconciliation.ScanCompletedSuccessfully);
        Assert.Equal(0, result.Scan.Total);
        Assert.Equal(0, result.Scan.Added);
        Assert.Equal(0, result.Scan.Failed);
        Assert.Equal(0, metadataReader.ReadCount);

        Assert.Empty(
            _trackRepository.GetBySourceId(_sourceId));
    }

    [Fact]
    public async Task ScanLibraryAsync_WhenTokenIsAlreadyCancelled_RaisesStartedAndCancelledEvents()
    {
        // Arrange
        CreateFile("Track1.mp3");

        CountingMetadataReader metadataReader = new();

        List<string> receivedEvents = RecordLifecycleEvents();

        using CancellationTokenSource cancellationTokenSource = new();

        cancellationTokenSource.Cancel();

        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => _service.ScanLibraryAsync(
                _libraryDirectory,
                _sourceId,
                metadataReader,
                cancellationToken: cancellationTokenSource.Token));

        Assert.Equal(
            new[] { "Started", "Cancelled" },
            receivedEvents);

        Assert.Equal(0, metadataReader.ReadCount);

        Assert.Empty(
            _trackRepository.GetBySourceId(_sourceId));
    }

    [Fact]
    public async Task ScanLibraryAsync_WhenCancelledDuringProcessing_RaisesStartedAndCancelledEvents()
    {
        // Arrange
        CreateFile("Track1.mp3");
        CreateFile("Track2.mp3");
        CreateFile("Track3.mp3");

        CountingMetadataReader metadataReader = new();

        List<string> receivedEvents = RecordLifecycleEvents();

        using CancellationTokenSource cancellationTokenSource = new();

        CallbackProgress<ScanProgress> progress = new(report =>
        {
            if (report.Stage == ScanStage.Processing &&
                report.ProcessedFiles == 1)
            {
                cancellationTokenSource.Cancel();
            }
        });

        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => _service.ScanLibraryAsync(
                _libraryDirectory,
                _sourceId,
                metadataReader,
                progress: progress,
                cancellationToken: cancellationTokenSource.Token));

        Assert.Equal(
            new[] { "Started", "Cancelled" },
            receivedEvents);

        Assert.True(cancellationTokenSource.IsCancellationRequested);

        Assert.Equal(1, metadataReader.ReadCount);

        MediaTrackRecord storedTrack = Assert.Single(
            _trackRepository.GetBySourceId(_sourceId));

        Assert.True(storedTrack.IsAvailable);
    }

    [Fact]
    public async Task ScanLibraryAsync_WhenDirectoryIsMissing_RaisesStartedAndFailedEvents()
    {
        // Arrange
        string missingLibraryPath = Path.Combine(
            _tempDirectory,
            "MissingLibrary");

        long missingSourceId = _sourceRepository.Add(
            new LibrarySourceRecord
            {
                Path = missingLibraryPath,
                Type = LibrarySourceType.Music,
                Enabled = true
            });

        CountingMetadataReader metadataReader = new();

        List<string> receivedEvents = RecordLifecycleEvents();

        // Act & Assert
        await Assert.ThrowsAsync<DirectoryNotFoundException>(
            () => _service.ScanLibraryAsync(
                missingLibraryPath,
                missingSourceId,
                metadataReader));

        Assert.Equal(
            new[] { "Started", "Failed" },
            receivedEvents);

        Assert.Equal(0, metadataReader.ReadCount);

        Assert.Empty(
            _trackRepository.GetBySourceId(missingSourceId));
    }

    [Fact]
    public async Task ScanLibraryAsync_StartedEvent_ContainsCorrectArguments()
    {
        // Arrange
        CountingMetadataReader metadataReader = new();

        ScanStartedEventArgs? receivedArgs = null;

        _service.ScanStarted += (_, e) =>
            receivedArgs = e;

        // Act
        await _service.ScanLibraryAsync(
            _libraryDirectory,
            _sourceId,
            metadataReader);

        // Assert
        Assert.NotNull(receivedArgs);
        Assert.Equal(_libraryDirectory, receivedArgs.FolderPath);
        Assert.Equal(_sourceId, receivedArgs.SourceId);
        Assert.False(receivedArgs.IsKaraoke);
    }

    [Fact]
    public async Task ScanLibraryAsync_CompletedEvent_ContainsReturnedResults()
    {
        // Arrange
        CreateFile("Track1.mp3");
        CreateFile("Track2.mp3");

        CountingMetadataReader metadataReader = new();

        ScanCompletedEventArgs? receivedArgs = null;

        _service.ScanCompleted += (_, e) =>
            receivedArgs = e;

        // Act
        var result = await _service.ScanLibraryAsync(
            _libraryDirectory,
            _sourceId,
            metadataReader);

        // Assert
        Assert.NotNull(receivedArgs);

        Assert.Equal(_libraryDirectory, receivedArgs.FolderPath);
        Assert.Equal(_sourceId, receivedArgs.SourceId);

        Assert.Same(
            result.Reconciliation,
            receivedArgs.Reconciliation);

        Assert.Same(
            result.Scan,
            receivedArgs.Scan);

        Assert.Equal(2, receivedArgs.Scan.Total);
        Assert.Equal(2, receivedArgs.Scan.Added);
        Assert.Equal(0, receivedArgs.Scan.Failed);
    }

    [Fact]
    public async Task ScanLibraryAsync_CancelledEvent_ContainsCorrectArguments()
    {
        // Arrange
        CountingMetadataReader metadataReader = new();

        ScanCancelledEventArgs? receivedArgs = null;

        _service.ScanCancelled += (_, e) =>
            receivedArgs = e;

        using CancellationTokenSource cancellationTokenSource = new();

        cancellationTokenSource.Cancel();

        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => _service.ScanLibraryAsync(
                _libraryDirectory,
                _sourceId,
                metadataReader,
                cancellationToken: cancellationTokenSource.Token));

        Assert.NotNull(receivedArgs);
        Assert.Equal(_libraryDirectory, receivedArgs.FolderPath);
        Assert.Equal(_sourceId, receivedArgs.SourceId);
    }

    [Fact]
    public async Task ScanLibraryAsync_FailedEvent_ContainsOriginalException()
    {
        // Arrange
        string missingLibraryPath = Path.Combine(
            _tempDirectory,
            "MissingLibrary");

        long missingSourceId = _sourceRepository.Add(
            new LibrarySourceRecord
            {
                Path = missingLibraryPath,
                Type = LibrarySourceType.Music,
                Enabled = true
            });

        CountingMetadataReader metadataReader = new();

        ScanFailedEventArgs? receivedArgs = null;

        _service.ScanFailed += (_, e) =>
            receivedArgs = e;

        // Act
        DirectoryNotFoundException exception =
            await Assert.ThrowsAsync<DirectoryNotFoundException>(
                () => _service.ScanLibraryAsync(
                    missingLibraryPath,
                    missingSourceId,
                    metadataReader));

        // Assert
        Assert.NotNull(receivedArgs);

        Assert.Equal(missingLibraryPath, receivedArgs.FolderPath);
        Assert.Equal(missingSourceId, receivedArgs.SourceId);

        Assert.Same(exception, receivedArgs.Exception);
    }

    [Fact]
    public async Task ScanLibraryAsync_Events_IdentifyPublishingServiceAsSender()
    {
        // Arrange
        CountingMetadataReader metadataReader = new();

        List<object?> receivedSenders = new();

        _service.ScanStarted += (sender, _) =>
            receivedSenders.Add(sender);

        _service.ScanCompleted += (sender, _) =>
            receivedSenders.Add(sender);

        _service.ScanCancelled += (sender, _) =>
            receivedSenders.Add(sender);

        _service.ScanFailed += (sender, _) =>
            receivedSenders.Add(sender);

        string missingLibraryPath = Path.Combine(
            _tempDirectory,
            "MissingLibrary");

        long missingSourceId = _sourceRepository.Add(
            new LibrarySourceRecord
            {
                Path = missingLibraryPath,
                Type = LibrarySourceType.Music,
                Enabled = true
            });

        using CancellationTokenSource cancellationTokenSource = new();

        cancellationTokenSource.Cancel();

        // Act - Successful scan
        await _service.ScanLibraryAsync(
            _libraryDirectory,
            _sourceId,
            metadataReader);

        // Act - Cancelled scan
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => _service.ScanLibraryAsync(
                _libraryDirectory,
                _sourceId,
                metadataReader,
                cancellationToken: cancellationTokenSource.Token));

        // Act - Failed scan
        await Assert.ThrowsAsync<DirectoryNotFoundException>(
            () => _service.ScanLibraryAsync(
                missingLibraryPath,
                missingSourceId,
                metadataReader));

        // Assert
        Assert.Equal(6, receivedSenders.Count);

        Assert.All(
            receivedSenders,
            sender => Assert.Same(_service, sender));
    }

    [Fact]
    public async Task ScanLibraryAsync_MultipleSubscribers_ReceiveEventsInRegistrationOrder()
    {
        // Arrange
        CreateFile("Track1.mp3");

        CountingMetadataReader metadataReader = new();

        List<string> receivedNotifications = new();

        _service.ScanCompleted += (_, _) =>
            receivedNotifications.Add("First");

        _service.ScanCompleted += (_, _) =>
            receivedNotifications.Add("Second");

        _service.ScanCompleted += (_, _) =>
            receivedNotifications.Add("Third");

        // Act
        var result = await _service.ScanLibraryAsync(
            _libraryDirectory,
            _sourceId,
            metadataReader);

        // Assert
        Assert.Equal(
            new[] { "First", "Second", "Third" },
            receivedNotifications);

        Assert.True(result.Reconciliation.ScanCompletedSuccessfully);
        Assert.Equal(1, result.Scan.Added);
        Assert.Equal(0, result.Scan.Failed);
    }

    [Fact]
    public async Task ScanLibraryAsync_UnsubscribedHandler_NoLongerReceivesEvents()
    {
        // Arrange
        CreateFile("Track1.mp3");

        CountingMetadataReader metadataReader = new();

        int firstSubscriberCount = 0;
        int secondSubscriberCount = 0;

        EventHandler<ScanCompletedEventArgs> firstHandler =
            (_, _) => firstSubscriberCount++;

        EventHandler<ScanCompletedEventArgs> secondHandler =
            (_, _) => secondSubscriberCount++;

        _service.ScanCompleted += firstHandler;
        _service.ScanCompleted += secondHandler;

        // Act - Both handlers are subscribed.
        await _service.ScanLibraryAsync(
            _libraryDirectory,
            _sourceId,
            metadataReader);

        // Assert - Both handlers received the notification.
        Assert.Equal(1, firstSubscriberCount);
        Assert.Equal(1, secondSubscriberCount);

        // Act - Remove the second handler.
        _service.ScanCompleted -= secondHandler;

        var result = await _service.ScanLibraryAsync(
            _libraryDirectory,
            _sourceId,
            metadataReader);

        // Assert
        Assert.Equal(2, firstSubscriberCount);
        Assert.Equal(1, secondSubscriberCount);

        Assert.Equal(1, result.Scan.Skipped);
        Assert.Equal(0, result.Scan.Failed);
        Assert.Equal(1, metadataReader.ReadCount);
    }

    [Fact]
    public async Task ScanLibraryAsync_WhenStartedSubscriberThrows_ContinuesScanning()
    {
        // Arrange
        string filePath = CreateFile("Track1.mp3");

        CountingMetadataReader metadataReader = new();

        bool subsequentSubscriberInvoked = false;

        _service.ScanStarted += (_, _) =>
            throw new InvalidOperationException(
                "Simulated started subscriber failure.");

        _service.ScanStarted += (_, _) =>
            subsequentSubscriberInvoked = true;

        List<string> receivedEvents = RecordLifecycleEvents();

        // Act
        var result = await _service.ScanLibraryAsync(
            _libraryDirectory,
            _sourceId,
            metadataReader);

        // Assert
        Assert.True(subsequentSubscriberInvoked);

        Assert.Equal(
            new[] { "Started", "Completed" },
            receivedEvents);

        Assert.True(result.Reconciliation.ScanCompletedSuccessfully);
        Assert.Equal(1, result.Scan.Added);
        Assert.Equal(0, result.Scan.Failed);
        Assert.Equal(1, metadataReader.ReadCount);

        MediaTrackRecord storedTrack = Assert.Single(
            _trackRepository.GetBySourceId(_sourceId));

        Assert.Equal(filePath, storedTrack.FilePath);
        Assert.True(storedTrack.IsAvailable);
    }

    [Fact]
    public async Task ScanLibraryAsync_WhenCompletedSubscriberThrows_PreservesSuccessfulOutcome()
    {
        // Arrange
        string filePath = CreateFile("Track1.mp3");

        CountingMetadataReader metadataReader = new();

        bool subsequentSubscriberInvoked = false;

        _service.ScanCompleted += (_, _) =>
            throw new InvalidOperationException(
                "Simulated completed subscriber failure.");

        _service.ScanCompleted += (_, _) =>
            subsequentSubscriberInvoked = true;

        List<string> receivedEvents = RecordLifecycleEvents();

        // Act
        var result = await _service.ScanLibraryAsync(
            _libraryDirectory,
            _sourceId,
            metadataReader);

        // Assert
        Assert.True(subsequentSubscriberInvoked);

        Assert.Equal(
            new[] { "Started", "Completed" },
            receivedEvents);

        Assert.True(result.Reconciliation.ScanCompletedSuccessfully);
        Assert.Equal(1, result.Scan.Total);
        Assert.Equal(1, result.Scan.Added);
        Assert.Equal(0, result.Scan.Failed);

        MediaTrackRecord storedTrack = Assert.Single(
            _trackRepository.GetBySourceId(_sourceId));

        Assert.Equal(filePath, storedTrack.FilePath);
        Assert.True(storedTrack.IsAvailable);
    }

    [Fact]
    public async Task ScanLibraryAsync_WhenCancelledSubscriberThrows_PreservesCancellation()
    {
        // Arrange
        CreateFile("Track1.mp3");

        CountingMetadataReader metadataReader = new();

        bool subsequentSubscriberInvoked = false;

        _service.ScanCancelled += (_, _) =>
            throw new InvalidOperationException(
                "Simulated cancelled subscriber failure.");

        _service.ScanCancelled += (_, _) =>
            subsequentSubscriberInvoked = true;

        List<string> receivedEvents = RecordLifecycleEvents();

        using CancellationTokenSource cancellationTokenSource = new();

        cancellationTokenSource.Cancel();

        // Act
        OperationCanceledException exception =
            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => _service.ScanLibraryAsync(
                    _libraryDirectory,
                    _sourceId,
                    metadataReader,
                    cancellationToken: cancellationTokenSource.Token));

        // Assert
        Assert.True(subsequentSubscriberInvoked);

        Assert.Equal(
            new[] { "Started", "Cancelled" },
            receivedEvents);

        Assert.Equal(
            cancellationTokenSource.Token,
            exception.CancellationToken);

        Assert.Equal(0, metadataReader.ReadCount);

        Assert.Empty(
            _trackRepository.GetBySourceId(_sourceId));
    }

    [Fact]
    public async Task ScanLibraryAsync_WhenFailedSubscriberThrows_PreservesOriginalException()
    {
        // Arrange
        string missingLibraryPath = Path.Combine(
            _tempDirectory,
            "MissingLibrary");

        long missingSourceId = _sourceRepository.Add(
            new LibrarySourceRecord
            {
                Path = missingLibraryPath,
                Type = LibrarySourceType.Music,
                Enabled = true
            });

        CountingMetadataReader metadataReader = new();

        ScanFailedEventArgs? receivedArgs = null;

        _service.ScanFailed += (_, _) =>
            throw new InvalidOperationException(
                "Simulated failed subscriber failure.");

        _service.ScanFailed += (_, e) =>
            receivedArgs = e;

        List<string> receivedEvents = RecordLifecycleEvents();

        // Act
        DirectoryNotFoundException exception =
            await Assert.ThrowsAsync<DirectoryNotFoundException>(
                () => _service.ScanLibraryAsync(
                    missingLibraryPath,
                    missingSourceId,
                    metadataReader));

        // Assert
        Assert.NotNull(receivedArgs);

        Assert.Same(exception, receivedArgs.Exception);

        Assert.Equal(missingLibraryPath, receivedArgs.FolderPath);
        Assert.Equal(missingSourceId, receivedArgs.SourceId);

        Assert.Equal(
            new[] { "Started", "Failed" },
            receivedEvents);

        Assert.Equal(0, metadataReader.ReadCount);

        Assert.Empty(
            _trackRepository.GetBySourceId(missingSourceId));
    }

    private string CreateFile(string fileName)
    {
        string filePath = Path.Combine(
            _libraryDirectory,
            fileName);

        File.WriteAllText(filePath, "Simulated audio content");

        return filePath;
    }

    private List<string> RecordLifecycleEvents()
    {
        List<string> receivedEvents = new();

        _service.ScanStarted += (_, _) =>
            receivedEvents.Add("Started");

        _service.ScanCompleted += (_, _) =>
            receivedEvents.Add("Completed");

        _service.ScanCancelled += (_, _) =>
            receivedEvents.Add("Cancelled");

        _service.ScanFailed += (_, _) =>
            receivedEvents.Add("Failed");

        return receivedEvents;
    }

    private sealed class CallbackProgress<T> : IProgress<T>
    {
        private readonly Action<T> _callback;

        public CallbackProgress(Action<T> callback)
        {
            _callback = callback;
        }

        public void Report(T value)
        {
            _callback(value);
        }
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDirectory))
        {
            Directory.Delete(_tempDirectory, recursive: true);
        }
    }
}
