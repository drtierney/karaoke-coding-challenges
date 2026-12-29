
using System.Diagnostics;
using KaraokeCodingChallenges.AsyncLibraryScanner.Demo;
using KaraokeCodingChallenges.Configuration;
using KaraokeCodingChallenges.IncrementalScanning;
using KaraokeCodingChallenges.LibraryScanner;
using KaraokeCodingChallenges.MediaLibraryDatabase;
using KaraokeCodingChallenges.MediaLibraryDatabase.Models;
using KaraokeCodingChallenges.MediaLibraryDatabase.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

const int fileCount = 500;
const int discoveryIterations = 10;
const int lookupIterations = 5;
const int queryIterations = 5;
const int allocationIterations = 5;

// Create a unique temporary directory for profiling.
string tempDirectory = Path.Combine(Path.GetTempPath(), $"karaoke-profiling-{Guid.NewGuid():N}");

string musicDirectory = Path.Combine(tempDirectory, "Music");
string databasePath = Path.Combine(tempDirectory, "library.db");

string connectionString = $"Data Source={databasePath};Pooling=True";

try
{
    Directory.CreateDirectory(musicDirectory);

    Console.WriteLine($"Temporary library: {musicDirectory}");
    Console.WriteLine();

    for (int i = 1; i <= fileCount; i++)
    {
        string filePath = Path.Combine(musicDirectory, $"Track-{i:D4}.mp3");

        File.WriteAllText(filePath, $"Simulated track {i}");
    }

    Console.WriteLine($"Created {fileCount} simulated MP3 files.");

    int actualCount = Directory.EnumerateFiles(musicDirectory, "*.mp3").Count();

    Console.WriteLine($"Verified {actualCount} MP3 files.");

    if (actualCount != fileCount)
    {
        throw new InvalidOperationException($"Expected {fileCount} files, but found {actualCount}.");
    }

    Console.WriteLine("Test library generated successfully.");

    MediaLibraryDatabaseInitializer initializer = new(connectionString);
    initializer.Initialize();

    IServiceCollection services = new ServiceCollection();

    services.AddLibraryScanningServices(connectionString);

    using ServiceProvider provider = services.BuildServiceProvider(validateScopes: true);

    using IServiceScope scope = provider.CreateScope();

    AsyncLibraryScanService asyncLibraryScanService = scope.ServiceProvider.GetRequiredService<AsyncLibraryScanService>();

    LibrarySourceRepository sourceRepository = scope.ServiceProvider.GetRequiredService<LibrarySourceRepository>();

    long sourceId = sourceRepository.Add(new LibrarySourceRecord
    {
        Path = musicDirectory,
        Type = LibrarySourceType.Music,
        Enabled = true
    });

    MediaTrackRepository trackRepository = scope.ServiceProvider.GetRequiredService<MediaTrackRepository>();

    AsyncDemoMetadataReader metadataReader = new();

    Console.WriteLine();
    Console.WriteLine($"Database: {databasePath}");
    Console.WriteLine($"Library Source ID: {sourceId}");
    Console.WriteLine("Database initialisation complete.");

    Stopwatch stopwatch = new();

    Console.WriteLine();
    Console.WriteLine("=== File Discovery Profiling ===");
    Console.WriteLine();

    LibraryScannerService scanner = new();

    // Warm up the scanner.
    await scanner.ScanAsync(musicDirectory);

    Console.WriteLine("Warm-up complete.");
    Console.WriteLine($"Expected files: {fileCount}");
    Console.WriteLine();

    List<double> discoveryMeasurements = new();

    for (int i = 1; i <= discoveryIterations; i++)
    {
        stopwatch.Restart();

        List<string> discoveredFiles = await scanner.ScanAsync(musicDirectory);

        stopwatch.Stop();

        if (discoveredFiles.Count != fileCount)
        {
            throw new InvalidOperationException($"Expected {fileCount} discovered files, but found {discoveredFiles.Count}.");
        }

        double elapsedMilliseconds = stopwatch.Elapsed.TotalMilliseconds;

        discoveryMeasurements.Add(elapsedMilliseconds);

        Console.WriteLine($"Run {i}: {elapsedMilliseconds:F3} ms");
    }

    Console.WriteLine();
    Console.WriteLine($"Average: {discoveryMeasurements.Average():F3} ms");
    Console.WriteLine($"Fastest: {discoveryMeasurements.Min():F3} ms");
    Console.WriteLine($"Slowest: {discoveryMeasurements.Max():F3} ms");

    Console.WriteLine();
    Console.WriteLine("=== Initial Library Scan Profiling ===");
    Console.WriteLine();

    stopwatch.Restart();

    var (_, initialScan) = await asyncLibraryScanService.ScanLibraryAsync(musicDirectory, sourceId, metadataReader);

    stopwatch.Stop();

    double initialScanMilliseconds = stopwatch.Elapsed.TotalMilliseconds;

    if (initialScan.Added != fileCount ||
        initialScan.Updated != 0 ||
        initialScan.Skipped != 0 ||
        initialScan.Failed != 0 ||
        metadataReader.ReadCount != fileCount)
    {
        throw new InvalidOperationException("Initial scan did not produce the expected results.");
    }

    Console.WriteLine($"Elapsed time: {initialScanMilliseconds:F3} ms");
    Console.WriteLine($"Added: {initialScan.Added}");
    Console.WriteLine($"Updated: {initialScan.Updated}");
    Console.WriteLine($"Skipped: {initialScan.Skipped}");
    Console.WriteLine($"Failed: {initialScan.Failed}");
    Console.WriteLine($"Metadata reads: {metadataReader.ReadCount}");

    Console.WriteLine();
    Console.WriteLine("=== Unchanged Library Scan Profiling ===");
    Console.WriteLine();

    stopwatch.Restart();

    var (_, unchangedScan) = await asyncLibraryScanService.ScanLibraryAsync(musicDirectory, sourceId, metadataReader);

    stopwatch.Stop();

    double unchangedScanMilliseconds = stopwatch.Elapsed.TotalMilliseconds;

    if (unchangedScan.Added != 0 ||
        unchangedScan.Updated != 0 ||
        unchangedScan.Skipped != fileCount ||
        unchangedScan.Failed != 0 ||
        metadataReader.ReadCount != fileCount)
    {
        throw new InvalidOperationException("Unchanged scan did not produce the expected results.");
    }

    Console.WriteLine($"Elapsed time: {unchangedScanMilliseconds:F3} ms");
    Console.WriteLine($"Added: {unchangedScan.Added}");
    Console.WriteLine($"Updated: {unchangedScan.Updated}");
    Console.WriteLine($"Skipped: {unchangedScan.Skipped}");
    Console.WriteLine($"Failed: {unchangedScan.Failed}");
    Console.WriteLine($"Metadata reads: {metadataReader.ReadCount}");

    // Verify the persisted tracks.
    IReadOnlyList<MediaTrackRecord> storedTracks = trackRepository.GetBySourceId(sourceId);

    if (storedTracks.Count != fileCount)
    {
        throw new InvalidOperationException($"Expected {fileCount} persisted tracks, but found {storedTracks.Count}.");
    }

    Console.WriteLine($"Persisted tracks: {storedTracks.Count}");

    Console.WriteLine();
    Console.WriteLine("=== SQLite Single Lookup Profiling ===");
    Console.WriteLine();

    string sampleFilePath = Path.Combine(musicDirectory, "Track-0001.mp3");

    stopwatch.Restart();

    MediaTrackRecord? sampleTrack = trackRepository.GetByFilePath(sampleFilePath);

    stopwatch.Stop();

    if (sampleTrack is null)
    {
        throw new InvalidOperationException("Expected track was not found in SQLite.");
    }

    Console.WriteLine($"Track: {sampleTrack.Title}");
    Console.WriteLine($"Elapsed time: {stopwatch.Elapsed.TotalMilliseconds:F3} ms");

    Console.WriteLine();
    Console.WriteLine("=== SQLite Batch Lookup Profiling ===");
    Console.WriteLine();

    List<string> trackPaths = Enumerable.Range(1, fileCount).Select(i => Path.Combine(musicDirectory, $"Track-{i:D4}.mp3")).ToList();

    // Warm up the repository lookup.
    _ = trackRepository.GetByFilePath(trackPaths[0]);

    List<double> lookupMeasurements = new();

    Console.WriteLine($"Expected tracks: {fileCount}");
    Console.WriteLine();

    for (int i = 1; i <= lookupIterations; i++)
    {
        List<MediaTrackRecord?> results = new(fileCount);

        stopwatch.Restart();

        foreach (string trackPath in trackPaths)
        {
            MediaTrackRecord? track = trackRepository.GetByFilePath(trackPath);

            results.Add(track);
        }

        stopwatch.Stop();

        if (results.Count != fileCount || results.Any(track => track is null))
        {
            throw new InvalidOperationException("One or more SQLite lookups failed.");
        }

        double elapsedMilliseconds = stopwatch.Elapsed.TotalMilliseconds;

        lookupMeasurements.Add(elapsedMilliseconds);

        Console.WriteLine($"Run {i}: {elapsedMilliseconds:F3} ms");
    }

    double averageBatchMilliseconds = lookupMeasurements.Average();

    double averageLookupMilliseconds = averageBatchMilliseconds / fileCount;

    Console.WriteLine();
    Console.WriteLine($"Average batch time: {averageBatchMilliseconds:F3} ms");
    Console.WriteLine($"Fastest batch: {lookupMeasurements.Min():F3} ms");
    Console.WriteLine($"Slowest batch: {lookupMeasurements.Max():F3} ms");
    Console.WriteLine($"Average per lookup: {averageLookupMilliseconds:F3} ms");

    Console.WriteLine();
    Console.WriteLine("=== SQLite Query Execution Profiling ===");
    Console.WriteLine();

    using (SqliteConnection connection = new(connectionString))
    {
        connection.Open();

        using SqliteCommand command = connection.CreateCommand();

        command.CommandText = """
            SELECT Id
            FROM Tracks
            WHERE FilePath = @filePath;
            """;

        SqliteParameter filePathParameter = command.Parameters.Add("@filePath", SqliteType.Text);

        // Warm up the query.
        filePathParameter.Value = trackPaths[0];

        if (command.ExecuteScalar() is not long)
        {
            throw new InvalidOperationException("SQLite query warm-up failed.");
        }

        List<double> queryMeasurements = new();

        Console.WriteLine($"Expected tracks: {fileCount}");
        Console.WriteLine();

        for (int i = 1; i <= queryIterations; i++)
        {
            List<long> trackIds = new(fileCount);

            stopwatch.Restart();

            foreach (string trackPath in trackPaths)
            {
                filePathParameter.Value = trackPath;

                object? result = command.ExecuteScalar();

                if (result is long trackId)
                {
                    trackIds.Add(trackId);
                }
            }

            stopwatch.Stop();

            if (trackIds.Count != fileCount ||
                trackIds.Any(id => id <= 0) ||
                trackIds.Distinct().Count() != fileCount)
            {
                throw new InvalidOperationException("One or more SQLite queries returned invalid results.");
            }

            double elapsedMilliseconds = stopwatch.Elapsed.TotalMilliseconds;

            queryMeasurements.Add(elapsedMilliseconds);

            Console.WriteLine($"Run {i}: {elapsedMilliseconds:F3} ms");
        }

        double averageQueryBatchMilliseconds = queryMeasurements.Average();

        double averageQueryMilliseconds = averageQueryBatchMilliseconds / fileCount;

        Console.WriteLine();
        Console.WriteLine($"Average batch time: {averageQueryBatchMilliseconds:F3} ms");
        Console.WriteLine($"Fastest batch: {queryMeasurements.Min():F3} ms");
        Console.WriteLine($"Slowest batch: {queryMeasurements.Max():F3} ms");
        Console.WriteLine($"Average per query: {averageQueryMilliseconds:F3} ms");
    }

    Console.WriteLine();
    Console.WriteLine("=== SQLite Index Inspection ===");
    Console.WriteLine();

    using (SqliteConnection connection = new(connectionString))
    {
        connection.Open();

        using SqliteCommand command = connection.CreateCommand();

        command.CommandText = "PRAGMA index_list('Tracks');";

        using SqliteDataReader reader = command.ExecuteReader();

        while (reader.Read())
        {
            string indexName = reader.GetString(1);
            bool isUnique = reader.GetInt32(2) == 1;
            string origin = reader.GetString(3);

            Console.WriteLine($"Index: {indexName}");
            Console.WriteLine($"Unique: {isUnique}");
            Console.WriteLine($"Origin: {origin}");
            Console.WriteLine();
        }
    }

    Console.WriteLine();
    Console.WriteLine("=== SQLite Query Execution Plan ===");
    Console.WriteLine();

    using (SqliteConnection connection = new(connectionString))
    {
        connection.Open();

        using SqliteCommand command = connection.CreateCommand();

        command.CommandText = """
            EXPLAIN QUERY PLAN
            SELECT
                Id,
                SourceId,
                Title,
                Artist,
                FilePath,
                DurationSeconds,
                IsKaraoke,
                FileSize,
                LastModifiedUtc,
                IsAvailable
            FROM Tracks
            WHERE FilePath = @filePath;
            """;

        command.Parameters.AddWithValue("@filePath", trackPaths[0]);

        using SqliteDataReader reader = command.ExecuteReader();

        while (reader.Read())
        {
            long id = reader.GetInt64(0);
            long parentId = reader.GetInt64(1);
            string detail = reader.GetString(3);

            Console.WriteLine($"Node: {id}");
            Console.WriteLine($"Parent: {parentId}");
            Console.WriteLine($"Detail: {detail}");
            Console.WriteLine();
        }
    }

    Console.WriteLine();
    Console.WriteLine("=== SQLite Repository Allocation Profiling ===");
    Console.WriteLine();

    // Warm up the repository lookup.
    _ = trackRepository.GetByFilePath(trackPaths[0]);

    List<long> allocationMeasurements = new();

    for (int i = 1; i <= allocationIterations; i++)
    {
        long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

        List<MediaTrackRecord?> results = new(fileCount);

        foreach (string trackPath in trackPaths)
        {
            MediaTrackRecord? track = trackRepository.GetByFilePath(trackPath);

            results.Add(track);
        }

        long allocatedAfter = GC.GetAllocatedBytesForCurrentThread();

        if (results.Count != fileCount ||
            results.Any(track => track is null))
        {
            throw new InvalidOperationException("One or more repository lookups failed.");
        }

        long allocatedBytes = allocatedAfter - allocatedBefore;

        allocationMeasurements.Add(allocatedBytes);

        Console.WriteLine($"Run {i}: {allocatedBytes:N0} bytes");
    }

    double averageAllocatedBytes = allocationMeasurements.Average();

    double averageBytesPerLookup = averageAllocatedBytes / fileCount;

    Console.WriteLine();
    Console.WriteLine($"Average batch allocation: {averageAllocatedBytes:N0} bytes");
    Console.WriteLine($"Average per lookup: {averageBytesPerLookup:N0} bytes");
    Console.WriteLine($"Average batch allocation: {averageAllocatedBytes / 1024.0:F2} KiB");

    Console.WriteLine();
    Console.WriteLine("=== SQLite ID-Only Allocation Profiling ===");
    Console.WriteLine();

    List<long> idAllocationMeasurements = new();

    using (SqliteConnection connection = new(connectionString))
    {
        connection.Open();

        using SqliteCommand command = connection.CreateCommand();

        command.CommandText = """
            SELECT Id
            FROM Tracks
            WHERE FilePath = @filePath;
            """;

        SqliteParameter filePathParameter = command.Parameters.Add("@filePath", SqliteType.Text);

        // Warm up the query.
        filePathParameter.Value = trackPaths[0];

        if (command.ExecuteScalar() is not long)
        {
            throw new InvalidOperationException("SQLite allocation query warm-up failed.");
        }

        for (int i = 1; i <= allocationIterations; i++)
        {
            long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

            List<long> trackIds = new(fileCount);

            foreach (string trackPath in trackPaths)
            {
                filePathParameter.Value = trackPath;

                object? result = command.ExecuteScalar();

                if (result is long trackId)
                {
                    trackIds.Add(trackId);
                }
            }

            long allocatedAfter = GC.GetAllocatedBytesForCurrentThread();

            if (trackIds.Count != fileCount ||
                trackIds.Any(id => id <= 0) ||
                trackIds.Distinct().Count() != fileCount)
            {
                throw new InvalidOperationException("One or more ID-only queries returned invalid results.");
            }

            long allocatedBytes = allocatedAfter - allocatedBefore;

            idAllocationMeasurements.Add(allocatedBytes);

            Console.WriteLine($"Run {i}: {allocatedBytes:N0} bytes");
        }
    }

    double averageIdAllocatedBytes = idAllocationMeasurements.Average();

    double averageIdBytesPerLookup = averageIdAllocatedBytes / fileCount;

    Console.WriteLine();
    Console.WriteLine($"Average batch allocation: {averageIdAllocatedBytes:N0} bytes");
    Console.WriteLine($"Average per query: {averageIdBytesPerLookup:N0} bytes");
    Console.WriteLine($"Average batch allocation: {averageIdAllocatedBytes / 1024.0:F2} KiB");

    Console.WriteLine();
    Console.WriteLine("=== Managed Allocation Comparison ===");
    Console.WriteLine();

    Console.WriteLine($"Repository lookups: {averageAllocatedBytes:N0} bytes");

    Console.WriteLine($"ID-only queries: {averageIdAllocatedBytes:N0} bytes");

    double allocationReduction = (1 - averageIdAllocatedBytes / averageAllocatedBytes) * 100;

    Console.WriteLine($"Allocation reduction: {allocationReduction:F1}%");

    Console.WriteLine();
    Console.WriteLine("Profiling completed successfully.");
}
finally
{
    // Release idle pooled SQLite connections before cleanup.
    SqliteConnection.ClearAllPools();

    // Remove the temporary music library and database.
    if (Directory.Exists(tempDirectory))
    {
        Directory.Delete(tempDirectory, recursive: true);

        Console.WriteLine("Temporary library cleaned up.");
    }
}
