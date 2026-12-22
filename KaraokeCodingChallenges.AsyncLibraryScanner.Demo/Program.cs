using KaraokeCodingChallenges.AsyncLibraryScanner.Demo;
using KaraokeCodingChallenges.Configuration;
using KaraokeCodingChallenges.IncrementalScanning;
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
using KaraokeCodingChallenges.MetadataReader;
using Microsoft.Extensions.DependencyInjection;

Console.WriteLine("Challenges 045-050 - Async Library Scanner Demo");
Console.WriteLine();

string tempDirectory = Path.Combine(Path.GetTempPath(), $"karaoke-async-demo-{Guid.NewGuid():N}");

string libraryPath = Path.Combine(tempDirectory, "Music");
string databasePath = Path.Combine(tempDirectory, "library.db");

string connectionString = $"Data Source={databasePath};Pooling=False";

Directory.CreateDirectory(libraryPath);

try
{
    IServiceCollection services = new ServiceCollection();

    services.AddLibraryScanningServices(connectionString);

    using ServiceProvider provider = services.BuildServiceProvider(validateScopes: true);

    using IServiceScope scope = provider.CreateScope();

    AsyncLibraryScanService asyncLibraryScanService = scope.ServiceProvider.GetRequiredService<AsyncLibraryScanService>();

    // Create simulated MP3 files.
    File.WriteAllText(Path.Combine(libraryPath, "Queen.mp3"), "Simulated MP3 content");
    File.WriteAllText(Path.Combine(libraryPath, "Muse.mp3"), "Simulated MP3 content");

    Console.WriteLine($"Library: {libraryPath}");
    Console.WriteLine($"Database: {databasePath}");


    // Initialise SQLite database.
    MediaLibraryDatabaseInitializer initializer = new(connectionString);
    initializer.Initialize();

    LibrarySourceRepository sourceRepository = scope.ServiceProvider.GetRequiredService<LibrarySourceRepository>();

    long sourceId = sourceRepository.Add(new LibrarySourceRecord
    {
        Path = libraryPath,
        Type = LibrarySourceType.Music,
        Enabled = true
    });

    Console.WriteLine($"Library Source ID: {sourceId}");

    MediaTrackRepository trackRepository = scope.ServiceProvider.GetRequiredService<MediaTrackRepository>();

    using ScanEventSubscriber subscriber = new(asyncLibraryScanService);

    AsyncDemoMetadataReader metadataReader = new();

    Console.WriteLine();
    Console.WriteLine("Initial Scan");
    Console.WriteLine("------------");

    // Await the complete scanning workflow.
    var (reconciliation, scan) =
        await ScanWithProgressAsync(
            asyncLibraryScanService,
            libraryPath,
            sourceId,
            metadataReader);


    // Display the scan results.
    PrintStatistics(reconciliation, scan);

    Console.WriteLine($"Metadata reads: {metadataReader.ReadCount}");

    Console.WriteLine();
    Console.WriteLine("Second Scan - Unchanged Files");
    Console.WriteLine("-----------------------------");

    // Run the same asynchronous workflow again.
    var (secondReconciliation, secondScan) =
        await ScanWithProgressAsync(
            asyncLibraryScanService,
            libraryPath,
            sourceId,
            metadataReader);

    // Display the results.
    PrintStatistics(secondReconciliation, secondScan);

    Console.WriteLine($"Metadata reads: {metadataReader.ReadCount}");

    IReadOnlyList<MediaTrackRecord> storedTracks = trackRepository.GetBySourceId(sourceId);

    Console.WriteLine($"Stored tracks:  {storedTracks.Count}");

    // Run the same asynchronous workflow again after a track is missing.
    Console.WriteLine();
    Console.WriteLine("Third Scan - Missing Track");
    Console.WriteLine("--------------------------");

    string musePath = Path.Combine(libraryPath, "Muse.mp3");

    File.Delete(musePath);

    var (thirdReconciliation, thirdScan) =
        await ScanWithProgressAsync(
            asyncLibraryScanService,
            libraryPath,
            sourceId,
            metadataReader);

    MediaTrackRecord? museTrack = trackRepository.GetByFilePath(musePath);

    // Display the results.
    PrintStatistics(thirdReconciliation, thirdScan);

    Console.WriteLine($"Metadata reads: {metadataReader.ReadCount}");

    IReadOnlyList<MediaTrackRecord> finalTracks = trackRepository.GetBySourceId(sourceId);

    Console.WriteLine($"Stored tracks:  {finalTracks.Count}");
    Console.WriteLine($"Available tracks: {finalTracks.Count(t => t.IsAvailable)}");

    Console.WriteLine($"Muse still stored: {museTrack is not null}");
    Console.WriteLine($"Muse marked unavailable: {museTrack is not null && !museTrack.IsAvailable}");

    // Run the same asynchronous workflow again with a cancellation triggered
    Console.WriteLine();
    Console.WriteLine("Fourth Scan - Cancellation");
    Console.WriteLine("--------------------------");

    HashSet<string> newFilePaths = new(StringComparer.OrdinalIgnoreCase)
    {
        Path.Combine(libraryPath, "Oasis.mp3"),
        Path.Combine(libraryPath, "Blur.mp3"),
        Path.Combine(libraryPath, "Coldplay.mp3")
    };

    foreach (string filePath in newFilePaths)
    {
        File.WriteAllText(filePath, "Simulated MP3 content");
    }

    using CancellationTokenSource cancellationTokenSource = new();

    Action<ScanProgress> cancellationProgressHandler = progress =>
    {
        PrintProgress(progress);

        // Check whether a new track has been successfully persisted.
        if (progress.Stage == ScanStage.Processing &&
            progress.CurrentFilePath is not null &&
            newFilePaths.Contains(progress.CurrentFilePath) &&
            trackRepository.GetByFilePath(progress.CurrentFilePath) is not null)
        {
            // Display the cancellation message.
            Console.WriteLine("Requesting cancellation after first new track...");

            // Request cancellation.
            cancellationTokenSource.Cancel();
        }
    };

    try
    {
        // Invoke the fourth scan.
        await ScanWithProgressAsync(
            asyncLibraryScanService,
            libraryPath,
            sourceId,
            metadataReader,
            cancellationToken: cancellationTokenSource.Token,
            synchronousProgressHandler: cancellationProgressHandler);

        Console.WriteLine("WARNING: Scan completed without cancellation.");
    }
    catch (OperationCanceledException)
        when (cancellationTokenSource.IsCancellationRequested)
    {
        Console.WriteLine();
        Console.WriteLine("Library scan cancelled.");
        Console.WriteLine("Completed database changes have been retained.");
    }

    // Display the database state after cancellation.
    IReadOnlyList<MediaTrackRecord> tracksAfterCancellation =
        trackRepository.GetBySourceId(sourceId);

    int newTracksPersisted = tracksAfterCancellation.Count(
        track => newFilePaths.Contains(track.FilePath));

    int newTracksRemaining = newFilePaths.Count - newTracksPersisted;

    Console.WriteLine();
    Console.WriteLine($"Metadata reads:       {metadataReader.ReadCount}");
    Console.WriteLine($"Stored tracks:        {tracksAfterCancellation.Count}");
    Console.WriteLine($"Available tracks:     {tracksAfterCancellation.Count(t => t.IsAvailable)}");
    Console.WriteLine($"Unavailable tracks:   {tracksAfterCancellation.Count(t => !t.IsAvailable)}");
    Console.WriteLine($"New tracks persisted: {newTracksPersisted}");
    Console.WriteLine($"New tracks remaining: {newTracksRemaining}");

    Console.WriteLine();
    Console.WriteLine("Stored tracks:");

    foreach (MediaTrackRecord track in tracksAfterCancellation)
    {
        string availability = track.IsAvailable
            ? "Available"
            : "Unavailable";

        Console.WriteLine(
            $"{Path.GetFileName(track.FilePath)} - {availability}");
    }

    // Restart the scan following cancellation.
    Console.WriteLine();
    Console.WriteLine("Fifth Scan - Restart After Cancellation");
    Console.WriteLine("---------------------------------------");

    using CancellationTokenSource restartTokenSource = new();

    // Record the metadata read count before restarting.
    int metadataReadsBeforeRestart = metadataReader.ReadCount;

    // Restart the asynchronous scanning workflow.
    var (fifthReconciliation, fifthScan) =
        await ScanWithProgressAsync(
            asyncLibraryScanService,
            libraryPath,
            sourceId,
            metadataReader,
            cancellationToken: restartTokenSource.Token);

    // Display the scan results.
    PrintStatistics(fifthReconciliation, fifthScan);

    // Retrieve the final database state.
    IReadOnlyList<MediaTrackRecord> tracksAfterRestart =
        trackRepository.GetBySourceId(sourceId);

    int newTracksPersistedAfterRestart = tracksAfterRestart.Count(
        track => newFilePaths.Contains(track.FilePath));

    int newTracksRemainingAfterRestart =
        newFilePaths.Count - newTracksPersistedAfterRestart;

    // Display the final statistics.
    Console.WriteLine();
    Console.WriteLine($"Metadata reads:       {metadataReader.ReadCount}");
    Console.WriteLine($"Additional reads:     {metadataReader.ReadCount - metadataReadsBeforeRestart}");
    Console.WriteLine($"Stored tracks:        {tracksAfterRestart.Count}");
    Console.WriteLine($"Available tracks:     {tracksAfterRestart.Count(t => t.IsAvailable)}");
    Console.WriteLine($"Unavailable tracks:   {tracksAfterRestart.Count(t => !t.IsAvailable)}");
    Console.WriteLine($"New tracks persisted: {newTracksPersistedAfterRestart}");
    Console.WriteLine($"New tracks remaining: {newTracksRemainingAfterRestart}");

    // Display individual track availability.
    Console.WriteLine();
    Console.WriteLine("Stored tracks:");

    foreach (MediaTrackRecord track in tracksAfterRestart)
    {
        string availability = track.IsAvailable
            ? "Available"
            : "Unavailable";

        Console.WriteLine(
            $"{Path.GetFileName(track.FilePath)} - {availability}");
    }

    Console.WriteLine();
    Console.WriteLine("Sixth Scan - Missing Directory");
    Console.WriteLine("--------------------------------");

    string missingLibraryPath = Path.Combine(
        tempDirectory,
        "MissingLibrary");

    long missingSourceId = sourceRepository.Add(new LibrarySourceRecord
    {
        Path = missingLibraryPath,
        Type = LibrarySourceType.Music,
        Enabled = true
    });

    try
    {
        await ScanWithProgressAsync(
            asyncLibraryScanService,
            missingLibraryPath,
            missingSourceId,
            metadataReader);
    }
    catch (DirectoryNotFoundException)
    {
        Console.WriteLine("Expected directory-not-found exception received.");
    }

    Console.WriteLine();
    Console.WriteLine("Seventh Scan - Multiple Subscribers");
    Console.WriteLine("-----------------------------------");

    EventHandler<ScanCompletedEventArgs> additionalHandler =
        (_, e) => Console.WriteLine($"Additional subscriber: Received completion notification for source {e.SourceId}.");

    asyncLibraryScanService.ScanCompleted += additionalHandler;

    await ScanWithProgressAsync(
        asyncLibraryScanService,
        libraryPath,
        sourceId,
        metadataReader);

    Console.WriteLine();
    Console.WriteLine("Eighth Scan - Event Unsubscription");
    Console.WriteLine("----------------------------------");

    asyncLibraryScanService.ScanCompleted -= additionalHandler;

    await ScanWithProgressAsync(
        asyncLibraryScanService,
        libraryPath,
        sourceId,
        metadataReader);

    Console.WriteLine();
    Console.WriteLine("Ninth Scan - Karaoke Persistence");
    Console.WriteLine("--------------------------------");

    string karaokePath = Path.Combine(tempDirectory, "Karaoke");

    Directory.CreateDirectory(karaokePath);

    string karaokeMp3Path = Path.Combine(karaokePath, "Queen - Bohemian Rhapsody.mp3");
    string karaokeCdgPath = Path.Combine(karaokePath, "Queen - Bohemian Rhapsody.cdg");

    File.WriteAllText(karaokeMp3Path, "Simulated MP3 content");
    File.WriteAllText(karaokeCdgPath, "Simulated CDG content");

    long karaokeSourceId = sourceRepository.Add(new LibrarySourceRecord
    {
        Path = karaokePath,
        Type = LibrarySourceType.Karaoke,
        Enabled = true
    });

    Console.WriteLine($"Karaoke Source Id: {karaokeSourceId}");

    var (ninthReconciliation, ninthScan) =
        await ScanWithProgressAsync(
            asyncLibraryScanService,
            karaokePath,
            karaokeSourceId,
            metadataReader,
            isKaraoke: true);

    PrintStatistics(ninthReconciliation, ninthScan);

    MediaTrackRecord? karaokeTrack = trackRepository.GetByFilePath(karaokeMp3Path);

    IKaraokeFileRepository karaokeFileRepository = scope.ServiceProvider.GetRequiredService<IKaraokeFileRepository>();

    string? cdgFile = karaokeTrack is not null ? karaokeFileRepository.GetByTrackId(karaokeTrack.Id) : null;

    Console.WriteLine($"Karaoke track stored: {karaokeTrack is not null}");
    Console.WriteLine($"Track marked karaoke: {karaokeTrack?.IsKaraoke == true}");
    Console.WriteLine($"Correct library source: {karaokeTrack?.SourceId == karaokeSourceId}");
    Console.WriteLine($"CDG companion stored: {cdgFile is not null}");
    Console.WriteLine($"CDG path matches: {string.Equals(karaokeCdgPath, cdgFile, StringComparison.OrdinalIgnoreCase)}");

}
finally
{
    if (Directory.Exists(tempDirectory))
    {
        Directory.Delete(tempDirectory, recursive: true);
    }
}



void PrintStatistics(
    LibraryReconciliationResult reconciliation,
    IncrementalScanSummary scan)
{
    Console.WriteLine($"Total:          {scan.Total}");
    Console.WriteLine($"Added:          {scan.Added}");
    Console.WriteLine($"Updated:        {scan.Updated}");
    Console.WriteLine($"Skipped:        {scan.Skipped}");
    Console.WriteLine($"Failed:         {scan.Failed}");
    Console.WriteLine($"Missing tracks: {reconciliation.MissingTrackCount}");
}

void PrintProgress(ScanProgress progress)
{
    switch (progress.Stage)
    {
        case ScanStage.Discovering:
            // Display discovery message.
            Console.WriteLine("Discovering media files...");
            break;

        case ScanStage.Reconciling:
            // Display reconciliation message.
            Console.WriteLine($"Reconciling library ({progress.TotalFiles} file(s))...");
            break;

        case ScanStage.Processing:
            if (progress.CurrentFilePath is null)
            {
                Console.WriteLine($"Processing {progress.TotalFiles} file(s)...");
            }
            else
            {
                Console.WriteLine($"[{progress.PercentageComplete:F1}%] {progress.ProcessedFiles}/{progress.TotalFiles} - {Path.GetFileName(progress.CurrentFilePath)}");
            }
            break;

        case ScanStage.Synchronizing:
            // Display synchronization message.
            Console.WriteLine("Synchronizing karaoke companions...");
            break;

        case ScanStage.Completed:
            // Display completion message.
            Console.WriteLine("Library scan completed (100%).");
            break;
    }
}

async Task<(LibraryReconciliationResult Reconciliation,
    IncrementalScanSummary Scan)> ScanWithProgressAsync(
        AsyncLibraryScanService service,
        string folderPath,
        long sourceId,
        IMetadataReader metadataReader,
        CancellationToken cancellationToken = default,
        Action<ScanProgress>? synchronousProgressHandler = null,
        bool isKaraoke = false)
{
    if (synchronousProgressHandler is not null)
    {
        IProgress<ScanProgress> synchronousProgress =
            new SynchronousScanProgress(synchronousProgressHandler);

        return await service.ScanLibraryAsync(
            folderPath,
            sourceId,
            metadataReader,
            progress: synchronousProgress,
            cancellationToken: cancellationToken,
            isKaraoke: isKaraoke);
    }

    SequentialProgressSynchronizationContext context = new();

    SynchronizationContext? originalContext =
        SynchronizationContext.Current;

    IProgress<ScanProgress> progress;

    try
    {
        SynchronizationContext.SetSynchronizationContext(context);

        progress = new Progress<ScanProgress>(PrintProgress);
    }
    finally
    {
        SynchronizationContext.SetSynchronizationContext(originalContext);
    }

    Task callbackTask = context.ProcessCallbacksAsync();

    try
    {
        return await service.ScanLibraryAsync(
            folderPath,
            sourceId,
            metadataReader,
            progress: progress,
            cancellationToken: cancellationToken,
            isKaraoke: isKaraoke);
    }
    finally
    {
        context.Complete();

        await callbackTask;
    }
}

public sealed class AsyncDemoMetadataReader : IMetadataReader
{
    public int ReadCount { get; private set; }

    public EmbeddedMetadata Read(string filePath)
    {
        ReadCount++;

        return new EmbeddedMetadata
        {
            Title = Path.GetFileNameWithoutExtension(filePath),
            Artist = "Demo Artist",
            Album = "Challenge 045 Demo",
            DurationSeconds = 180
        };
    }
}
