using KaraokeCodingChallenges.AsyncLibraryScanner.Demo;
using KaraokeCodingChallenges.Configuration;
using KaraokeCodingChallenges.IncrementalScanning;
using KaraokeCodingChallenges.IncrementalScanning.Enums;
using KaraokeCodingChallenges.IncrementalScanning.Models;
using KaraokeCodingChallenges.IncrementalScanning.Services;
using KaraokeCodingChallenges.LibraryScanner;
using KaraokeCodingChallenges.MediaLibraryDatabase;
using KaraokeCodingChallenges.MediaLibraryDatabase.Models;
using KaraokeCodingChallenges.MediaLibraryDatabase.Repositories;
using KaraokeCodingChallenges.MediaLibraryDatabase.Services;
using KaraokeCodingChallenges.MetadataReader;


Console.WriteLine("Challenges 045-046 - Async Library Scanner Demo");
Console.WriteLine();

string tempDirectory = Path.Combine(Path.GetTempPath(), $"karaoke-async-demo-{Guid.NewGuid():N}");

string libraryPath = Path.Combine(tempDirectory, "Music");
string databasePath = Path.Combine(tempDirectory, "library.db");

string connectionString = $"Data Source={databasePath};Pooling=False";

Directory.CreateDirectory(libraryPath);

try
{
    // Create simulated MP3 files.
    File.WriteAllText(Path.Combine(libraryPath, "Queen.mp3"), "Simulated MP3 content");
    File.WriteAllText(Path.Combine(libraryPath, "Muse.mp3"), "Simulated MP3 content");

    Console.WriteLine($"Library: {libraryPath}");
    Console.WriteLine($"Database: {databasePath}");


    // Initialise SQLite database.
    MediaLibraryDatabaseInitializer initializer = new(connectionString);
    initializer.Initialize();

    LibrarySourceRepository sourceRepository = new(connectionString);

    long sourceId = sourceRepository.Add(new LibrarySourceRecord
    {
        Path = libraryPath,
        Type = LibrarySourceType.Music,
        Enabled = true
    });

    Console.WriteLine($"Library Source ID: {sourceId}");

    MediaTrackRepository trackRepository = new(connectionString);
    KaraokeFileRepository karaokeFileRepository = new(connectionString);

    FileFingerprintProvider fingerprintProvider = new();
    FileChangeDetector changeDetector = new();

    ScannedTrackPersistenceService persistenceService = new(trackRepository, connectionString);

    IncrementalScanService incrementalScanService = new(trackRepository, fingerprintProvider, changeDetector, persistenceService);

    LibraryReconciliationService reconciliationService = new();

    LibraryReconciliationPersistenceService reconciliationPersistenceService = new(connectionString);

    LibraryScanOrchestrationService orchestrationService = new(
        trackRepository,
        fingerprintProvider,
        reconciliationService,
        reconciliationPersistenceService,
        incrementalScanService,
        karaokeFileRepository);

    LibraryScannerService libraryScannerService = new();

    AsyncLibraryScanService asyncLibraryScanService = new(libraryScannerService, orchestrationService);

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
        IMetadataReader metadataReader)
{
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
            progress: progress);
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
