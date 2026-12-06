
using KaraokeCodingChallenges.Configuration;
using KaraokeCodingChallenges.IncrementalScanning.Models;
using KaraokeCodingChallenges.IncrementalScanning.Services;
using KaraokeCodingChallenges.LibraryScanner;
using KaraokeCodingChallenges.MediaLibraryDatabase;
using KaraokeCodingChallenges.MediaLibraryDatabase.Models;
using KaraokeCodingChallenges.MediaLibraryDatabase.Repositories;
using KaraokeCodingChallenges.MediaLibraryDatabase.Services;

namespace KaraokeCodingChallenges.IncrementalScanning.Tests;

public class AsyncLibraryScanServiceTests
{
    [Fact]
    public async Task ScanLibraryAsync_WhenNewFileDiscovered_PersistsTrack()
    {
        // Arrange
        string tempDirectory = Path.Combine(Path.GetTempPath(), $"karaoke-async-{Guid.NewGuid():N}");

        string databasePath = Path.Combine(tempDirectory, "library.db");
        string connectionString = $"Data Source={databasePath};Pooling=False";

        string filePath = Path.Combine(tempDirectory, "Queen.mp3");

        Directory.CreateDirectory(tempDirectory);

        try
        {
            File.WriteAllText(filePath, "Simulated MP3 content");

            MediaLibraryDatabaseInitializer initializer = new(connectionString);
            initializer.Initialize();

            LibrarySourceRepository sourceRepository = new(connectionString);

            MediaTrackRepository trackRepository = new(connectionString);

            long sourceId = sourceRepository.Add(
                new LibrarySourceRecord
                {
                    Path = tempDirectory,
                    Type = LibrarySourceType.Music,
                    Enabled = true
                });

            FileFingerprintProvider fingerprintProvider = new();
            FileChangeDetector changeDetector = new();

            ScannedTrackPersistenceService persistenceService = new(trackRepository, connectionString);

            IncrementalScanService incrementalScanService = new(
                trackRepository,
                fingerprintProvider,
                changeDetector,
                persistenceService);

            LibraryReconciliationService reconciliationService = new();

            LibraryReconciliationPersistenceService reconciliationPersistenceService = new(connectionString);

            KaraokeFileRepository karaokeFileRepository = new(connectionString);

            LibraryScanOrchestrationService orchestrationService = new(
                trackRepository,
                fingerprintProvider,
                reconciliationService,
                reconciliationPersistenceService,
                incrementalScanService,
                karaokeFileRepository);

            LibraryScannerService scanner = new();

            AsyncLibraryScanService asyncService = new(
                scanner,
                orchestrationService);

            CountingMetadataReader metadataReader = new();

            // Act
            var (reconciliation, scan) =
                await asyncService.ScanLibraryAsync(
                    tempDirectory,
                    sourceId,
                    metadataReader);

            // Assert - Reconciliation
            Assert.True(reconciliation.ScanCompletedSuccessfully);
            Assert.Equal(0, reconciliation.StoredTrackCount);
            Assert.Equal(1, reconciliation.ScannedTrackCount);

            // Assert - Scanning
            Assert.Equal(1, scan.Total);
            Assert.Equal(1, scan.Added);
            Assert.Equal(0, scan.Updated);
            Assert.Equal(0, scan.Skipped);
            Assert.Equal(0, scan.Failed);

            // Assert - Metadata extraction
            Assert.Equal(1, metadataReader.ReadCount);

            // Assert - SQLite persistence
            IReadOnlyList<MediaTrackRecord> storedTracks = trackRepository.GetBySourceId(sourceId);

            MediaTrackRecord storedTrack = Assert.Single(storedTracks);

            Assert.Equal(sourceId, storedTrack.SourceId);
            Assert.Equal(filePath, storedTrack.FilePath);
            Assert.True(storedTrack.IsAvailable);
            Assert.NotNull(storedTrack.FileSize);
            Assert.NotNull(storedTrack.LastModifiedUtc);
        }
        finally
        {
            if (Directory.Exists(tempDirectory))
            {
                Directory.Delete(tempDirectory, recursive: true);
            }
        }
    }


    [Fact]
    public async Task ScanLibraryAsync_WhenDirectoryIsMissing_PreservesExistingTracks()
    {
        // Arrange
        string tempDirectory = Path.Combine(Path.GetTempPath(), $"karaoke-async-missing-{Guid.NewGuid():N}");

        string databasePath = Path.Combine(tempDirectory, "library.db");
        string missingLibraryPath = Path.Combine(tempDirectory, "MissingLibrary");
        string existingTrackPath = Path.Combine(missingLibraryPath, "Queen.mp3");

        string connectionString = $"Data Source={databasePath};Pooling=False";

        Directory.CreateDirectory(tempDirectory);

        try
        {
            MediaLibraryDatabaseInitializer initializer = new(connectionString);
            initializer.Initialize();

            LibrarySourceRepository sourceRepository = new(connectionString);
            MediaTrackRepository trackRepository = new(connectionString);

            long sourceId = sourceRepository.Add(new LibrarySourceRecord
            {
                Path = missingLibraryPath,
                Type = LibrarySourceType.Music,
                Enabled = true
            });

            long trackId = trackRepository.Add(new MediaTrackRecord
            {
                SourceId = sourceId,
                FilePath = existingTrackPath,
                Title = "Bohemian Rhapsody",
                Artist = "Queen",
                DurationSeconds = 354,
                IsAvailable = true
            });

            FileFingerprintProvider fingerprintProvider = new();
            FileChangeDetector changeDetector = new();

            ScannedTrackPersistenceService persistenceService = new(trackRepository, connectionString);

            IncrementalScanService incrementalScanService = new(
                trackRepository,
                fingerprintProvider,
                changeDetector,
                persistenceService);

            LibraryReconciliationService reconciliationService = new();

            LibraryReconciliationPersistenceService reconciliationPersistenceService = new(connectionString);

            KaraokeFileRepository karaokeFileRepository = new(connectionString);

            LibraryScanOrchestrationService orchestrationService = new(
                trackRepository,
                fingerprintProvider,
                reconciliationService,
                reconciliationPersistenceService,
                incrementalScanService,
                karaokeFileRepository);

            AsyncLibraryScanService asyncService = new(
                new LibraryScannerService(),
                orchestrationService);

            CountingMetadataReader metadataReader = new();

            // Act & Assert - Missing directory throws.
            await Assert.ThrowsAsync<DirectoryNotFoundException>(
                async () => await asyncService.ScanLibraryAsync(
                    missingLibraryPath,
                    sourceId,
                    metadataReader));

            // Assert - Existing database record is preserved.
            MediaTrackRecord? storedTrack = trackRepository.GetById(trackId);

            Assert.NotNull(storedTrack);
            Assert.True(storedTrack.IsAvailable);
            Assert.Equal(trackId, storedTrack.Id);
            Assert.Equal(existingTrackPath, storedTrack.FilePath);

            // No metadata extraction should have occurred.
            Assert.Equal(0, metadataReader.ReadCount);
        }
        finally
        {
            if (Directory.Exists(tempDirectory))
            {
                Directory.Delete(tempDirectory, recursive: true);
            }
        }
    }

}
