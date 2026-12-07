# Challenges 040–042, 044–046 - Incremental Library Scanning and Integration

Introduces incremental media library scanning, reconciliation and event-driven library updates using filesystem fingerprints and SQLite persistence.

Challenge 040 avoids unnecessary metadata extraction for unchanged files. Challenge 041 reconciles persisted records against completed filesystem discoveries. Challenge 042 extends these capabilities with `FileSystemWatcher` notifications, debouncing and automatic SQLite updates when supported media files change.

Challenge 044 integrates MP3+CDG persistence and companion synchronisation. Challenge 045 introduces asynchronous scanning and orchestration entry points using `Task.Run()` and `async`/`await`. Challenge 046 introduces strongly typed scan progress reporting using `IProgress<ScanProgress>`, allowing callers to receive scanning stage notifications, file counts and processing percentages throughout the asynchronous library scanning workflow.

## Concepts Practised

- Filesystem metadata and `FileInfo`
- File size and last-modified UTC timestamps
- Nullable database fields and SQLite schema migrations
- Change detection and set comparison
- Service composition and incremental processing
- Conditional persistence and database transactions
- Exception handling and failed-discovery safeguards
- Batch scanning and statistics
- Preserving persisted track identity
- `FileSystemWatcher`
- Asynchronous event handling
- Debouncing and event coordination
- `Task` and `Task.Run()`
- `async` and `await`
- Asynchronous service coordination
- `IProgress<T>` and `Progress<T>`
- Strongly typed progress models
- Calculated read-only properties
- Floating-point percentage calculations
- Optional progress reporting
- Separation of scanning logic and presentation
- Progress reporting through asynchronous service layers

## Challenge 040 - Incremental Library Scanning

Challenge 040 introduces the `KaraokeCodingChallenges.IncrementalScanning` project and extends SQLite track records with filesystem fingerprints.

A fingerprint contains:

- `FilePath` - the full path to the media file.
- `FileSize` - the file size in bytes.
- `LastModifiedUtc` - the file's last-modified UTC timestamp.

These values allow files to be classified without extracting their embedded metadata on every scan.

### `FileFingerprint` and `FileFingerprintProvider`

`FileFingerprint` represents the current filesystem state. `FileFingerprintProvider` validates the supplied path, checks that the file exists, resolves its full path and retrieves its size and last-modified UTC timestamp.

### `FileChangeStatus` and `FileChangeDetector`

`FileChangeDetector` compares a current fingerprint with the previous persisted fingerprint. Supported classifications are:

- `New` - no corresponding stored track exists.
- `Modified` - file size or last-modified timestamp differs, or the stored fingerprint is incomplete.
- `Unchanged` - the current and previous fingerprints match.

### `IncrementalScanService`

Coordinates the existing media library repository, metadata reader and scan persistence service.

- `CheckFile()` classifies one file without reading its embedded metadata.
- `ProcessFile()` scans and persists one new or modified file, returning `null` when unchanged.
- `ProcessFiles()` processes multiple paths and returns a summary.

For new or modified files, the service retrieves a fingerprint, checks the stored track, extracts metadata, verifies the fingerprint again and persists the result only when extraction succeeds and the file has not changed during extraction.

Unchanged files are skipped without metadata extraction. Files that fail metadata extraction are not updated with a new fingerprint, allowing them to be retried.

### `IncrementalScanSummary`

Reports `Total`, `Added`, `Updated`, `Skipped` and `Failed` counts. Expected per-file filesystem exceptions are counted as failures without preventing subsequent files from being processed.

### SQLite Fingerprint Integration

Challenge 040 adds two nullable columns to `Tracks`:

| Column | SQLite type | Purpose |
|---|---|---|
| `FileSize` | `INTEGER` | Stored file size in bytes |
| `LastModifiedUtc` | `TEXT` | Stored UTC modification timestamp |

The database initializer adds missing columns to existing databases. They remain nullable to support records created before fingerprint persistence.

`MediaTrackRecord`, `MediaTrackRepository`, `ScannedTrackMapper` and `ScannedTrackPersistenceService` support inserting and updating fingerprints, retaining record IDs, and preserving existing values when no replacement is provided. Timestamps use an ISO 8601 round-trip representation.

### Incremental Scanning Workflow

```mermaid
flowchart TD
    A[File path] --> B[Read fingerprint]
    B --> C[Find stored track]
    C --> D{File classification}
    D -->|Unchanged| E[Skip metadata extraction]
    D -->|New or Modified| F[Extract metadata]
    F --> G{Extraction successful?}
    G -->|No| H[Record failure]
    G -->|Yes| I[Check fingerprint again]
    I --> J{Fingerprint unchanged?}
    J -->|No| H
    J -->|Yes| K[Insert or update track]
```

## Challenge 041 - Library Reconciliation

Extends incremental scanning by comparing discovered filesystem paths against persisted SQLite tracks for a specific library source.

### Reconciliation Behaviour

`LibraryReconciliationService` identifies:

- **Present tracks** - their stored paths are included in the discovered paths.
- **Missing tracks** - their stored paths were not discovered and no move was identified.
- **Moved tracks** - an unambiguous match links a previously stored track to a newly discovered file.

Missing tracks are marked unavailable rather than deleted. Their IDs and existing metadata are preserved, allowing previously unavailable tracks to become available again when rediscovered.

`LibraryReconciliationResult` reports the source ID, stored and scanned counts, classified tracks, move matches and discovery-success state.

### Moved-File Detection

`FileMoveDetector` compares stored and newly discovered file fingerprints using file size and last-modified UTC timestamp.

A match is considered only within the same library source, with complete fingerprint data and differing old and new paths. A move is accepted only when the match is unambiguous in both directions: one stored track matches one new path, and vice versa.

Ambiguous candidates remain unmatched. Fingerprints are **heuristic**: different files can share a size and timestamp. No file-content hashing is performed in this challenge.

### SQLite Availability and Transactions

The `Tracks` table includes `IsAvailable INTEGER NOT NULL DEFAULT 1`, with a constraint limiting values to `0` or `1`. The initializer migrates existing databases to add the column when necessary.

`LibraryReconciliationPersistenceService` applies reconciliation inside a SQLite transaction:

- Missing tracks become unavailable (`IsAvailable = 0`).
- Present tracks become available (`IsAvailable = 1`).
- Moved tracks retain their ID while their path is updated and availability restored.

Updates are constrained by source ID. Failed updates or an unexpected original path cause rollback rather than partial application. Reconciliation results from failed discoveries are not applied.

### `LibraryScanOrchestrationService`

`Reconcile()` loads tracks for the source, safely reports unsuccessful discoveries without updating SQLite, fingerprints newly discovered paths and applies the resulting reconciliation for successful discovery.

`ProcessLibrary()` requires a completed filesystem discovery and coordinates both phases:

1. Compare discovered paths with persisted source tracks.
2. Fingerprint unknown paths and detect eligible moves.
3. Persist availability and moved-path changes transactionally.
4. Run `IncrementalScanService.ProcessFiles()` to insert new tracks, update modified tracks and skip unchanged tracks.
5. Return the reconciliation result and scan summary.

Reconciliation occurs before incremental scanning so moved files retain their existing IDs and are not inserted as duplicates. The two phases are **not** one shared database transaction.

**Discovery responsibility:** The caller supplies the scanned paths and an accurate `discoveryCompletedSuccessfully` flag. An incomplete filesystem discovery must not be presented as successful, as missing-track classification depends on a complete snapshot. A fingerprint-read failure before reconciliation is applied prevents partial reconciliation updates; individual metadata extraction failures during the subsequent scan are reported separately.

### Reconciliation Workflow

```mermaid
flowchart TD
    A[Discovered paths and success status] --> B{Discovery complete?}
    B -->|No| C[Return failure without availability updates]
    B -->|Yes| D[Load tracks for source]
    D --> E[Fingerprint new paths]
    E --> F[Classify present, missing and moved]
    F --> G[Apply reconciliation transaction]
    G --> H[Run incremental scan]
    H --> I[Return reconciliation and scan results]
```


## Challenge 042 - File System Watcher Library Updates

Extends incremental scanning with filesystem notifications so supported media changes can update the SQLite library without requiring a full manual rescan.

### `LibraryFileWatcher`

Wraps `FileSystemWatcher` and monitors a configured directory, including its subdirectories.

Exposes notifications for:

- `FileCreated`
- `FileChanged`
- `FileDeleted`
- `FileRenamed`
- `WatcherError`

`RawFileChanged` provides optional diagnostic output before change notifications are debounced.

The watcher supports starting, stopping and disposal. Pending changed-file notifications are cancelled when appropriate.

### `FileEventDebouncer`

Consolidates repeated notifications for the same file path.

- Maintains separate pending operations for different paths.
- Cancels earlier pending callbacks when another event arrives for the same path.
- Supports cancelling all pending callbacks or those associated with a specific path.
- Uses cancellation tokens to avoid executing superseded delayed callbacks.

The default watcher debounce interval is 500 milliseconds.

### `WatchedLibraryUpdateService`

Coordinates existing media scanning, fingerprint detection and SQLite persistence.

Supported operations:

- `HandleCreated()` - scans a file and persists its metadata and fingerprint.
- `HandleChanged()` - compares fingerprints and rescans files when necessary.
- `HandleDeleted()` - marks a stored track unavailable without deleting its record.
- `HandleRenamed()` - updates a stored file path while preserving the track ID.

Unchanged, available tracks skip unnecessary metadata extraction. Previously unavailable tracks can be processed again when their files reappear.

Rename conflicts are rejected when the destination path already belongs to a different stored track.

### `WatchedLibraryEventCoordinator`

Connects `LibraryFileWatcher` notifications to `WatchedLibraryUpdateService`.

Each coordinator is associated with a library source ID and a karaoke classification flag.

Created and changed notifications use deferred processing. Deletion and rename notifications cancel relevant pending operations before updating the database.

The coordinator also:

- Filters supported file extensions.
- Handles renames between supported and unsupported extensions.
- Serializes its database update operations through a shared synchronization lock.
- Rechecks relevant filesystem state before applying operations.
- Reports processing failures through `ProcessingError`.
- Unsubscribes from watcher events and cancels pending work when disposed.

### Extension Transition Behaviour

| Operation | Behaviour |
|---|---|
| `.mp3` created | Scan and persist the track |
| `.mp3` modified | Compare fingerprints and update if changed |
| `.mp3` deleted | Mark the track unavailable |
| `.mp3` renamed to `.mp3` | Update the stored path and preserve its ID |
| `.mp3` renamed to unsupported extension | Mark the original track unavailable |
| Unsupported extension renamed to `.mp3` | Scan and persist the newly supported file |

### Event-Driven Update Workflow

```mermaid
flowchart TD
    A[Filesystem notification] --> B[LibraryFileWatcher]
    B --> C[WatchedLibraryEventCoordinator]
    C --> D{Event type}
    D -->|Created or Changed| E[Debounce and compare fingerprints]
    E --> F[Scan and persist if necessary]
    D -->|Deleted| G[Mark unavailable]
    D -->|Renamed| H[Update path or availability]
    F --> I[SQLite media library]
    G --> I
    H --> I
```

### Scope and Limitations

- The current event coordinator processes `.mp3` as its supported primary media format.
- MP3+CDG companion synchronisation is supported through the Challenge 044 full-library scanning workflow. Automatic companion synchronisation through filesystem watcher events remains outside the current watcher implementation.
- Debouncing reduces duplicate processing but does not guarantee that a large file has finished copying.
- Transient scanning failures do not currently trigger an automatic retry.
- Synchronization protects coordinator-managed database operations but does not coordinate independent external writers.
- Filesystem notifications are not a substitute for periodic full-library reconciliation. Missed events or watcher failures may require a subsequent scan.

These limitations will be revisited during later integration and reliability work.

## Challenge 044 - Persistent Library Milestone Integration

Challenge 044 extends the incremental scanning and reconciliation workflow to support MP3+CDG karaoke libraries.

### Karaoke-Aware Library Scanning

`LibraryScanOrchestrationService.ProcessLibrary()` now supports karaoke library discovery containing both MP3 and CDG files.

For karaoke sources:

- Only MP3 files are processed as media tracks.
- Matching CDG files are identified using `KaraokeFilePairingService`.
- Matched MP3+CDG pairs are passed to incremental scanning for transactional persistence.
- Unchanged MP3 files skip metadata extraction.
- CDG companion relationships are synchronised independently of MP3 fingerprint changes.

CDG files are stored as companion relationships rather than separate track records.

### Transactional MP3+CDG Processing

`IncrementalScanService` integrates with `KaraokeLibraryPersistenceService` to persist matching MP3+CDG pairs.

Track metadata, fingerprints and CDG relationships are committed within a single transaction for each matched pair.

If CDG persistence fails, the associated track insert or update is rolled back.

Standalone MP3 files continue to use standard track persistence.

### Companion Relationship Synchronisation

After incremental scanning, `LibraryScanOrchestrationService` synchronises CDG relationships for available tracks.

This supports:

- Adding a CDG companion to an unchanged MP3.
- Removing a CDG companion without rescanning the MP3.
- Avoiding unnecessary database updates when the relationship is unchanged.
- Retaining existing CDG relationships for unavailable tracks when their companion files remain present.

The complete workflow is demonstrated in [Challenge 044 – Persistent Library Milestone](../KaraokeCodingChallenges.PersistentLibraryMilestone/README.md).

## Challenge 045 - Async Library Scanner

Challenge 045 introduces asynchronous entry points for library scanning and processing while preserving the existing synchronous scanning, reconciliation and SQLite persistence functionality.

### Asynchronous Library Processing

`LibraryScanOrchestrationService` now provides `ProcessLibraryAsync()`.

The method uses `Task.Run()` to execute the existing `ProcessLibrary()` workflow on a ThreadPool thread.

This allows callers to await the operation without executing the entire synchronous processing workflow directly on the calling thread.

### AsyncLibraryScanService

`AsyncLibraryScanService` coordinates the asynchronous scanning workflow.

Its `ScanLibraryAsync()` method:

1. Validates that the supplied library directory exists.
2. Awaits `LibraryScannerService.ScanAsync()` to discover supported media files.
3. Awaits `LibraryScanOrchestrationService.ProcessLibraryAsync()` to reconcile and process the discovered files.
4. Returns the reconciliation result and incremental scan summary.

Discovery and processing are performed sequentially.

A missing library directory causes a `DirectoryNotFoundException`, preventing reconciliation against an empty discovery result.

### Testing

Automated tests verify that:

- Asynchronous orchestration persists newly discovered tracks.
- The coordinator discovers and persists files using the existing services.
- Missing library directories are rejected without marking existing tracks unavailable.

The complete solution passed 428 tests during Challenge 045 validation.

### Limitations

The asynchronous methods offload synchronous operations using `Task.Run()`; they do not introduce native asynchronous filesystem, metadata or SQLite I/O.

Concurrent scans using shared service instances are not guaranteed to be safe.

Directory existence checks do not guarantee that filesystem discovery will complete successfully if the directory becomes inaccessible during scanning.

Progress reporting is introduced in Challenge 046. Cancellation support is deferred to Challenge 047.

### Demonstration

The [Async Library Scanner Demo](../KaraokeCodingChallenges.AsyncLibraryScanner.Demo/README.md) demonstrates initial scanning, unchanged-file skipping and missing-track reconciliation using asynchronous coordination.

## Challenge 046 - Scan Progress Reporting

Challenge 046 extends the asynchronous library scanning workflow with optional, strongly typed progress reporting using `IProgress<ScanProgress>`.

Callers can receive progress notifications without introducing dependencies on a console application, graphical interface or specific presentation framework.

### `ScanStage`

The `ScanStage` enum represents the different stages of the library scanning workflow.

| Stage | Description |
|---|---|
| `Discovering` | Discover supported media files within the library |
| `Reconciling` | Compare discovered files with persisted track records |
| `Processing` | Process files through the incremental scanning service |
| `Synchronizing` | Synchronise karaoke companion relationships |
| `Completed` | Indicate that the scanning workflow has finished |

The `Synchronizing` stage is only reported for karaoke sources.

### `ScanProgress`

The `ScanProgress` model provides a strongly typed representation of each progress notification.

| Property | Type | Description |
|---|---|---|
| `Stage` | `ScanStage` | Current scanning stage |
| `TotalFiles` | `int` | Total number of files selected for processing |
| `ProcessedFiles` | `int` | Number of files attempted |
| `CurrentFilePath` | `string?` | File associated with the current progress notification |
| `PercentageComplete` | `double` | Calculated file processing percentage |

The supplied properties use `init` accessors. `PercentageComplete` is a calculated, read-only property.

The percentage calculation:

- Uses floating-point division to preserve fractional percentages.
- Returns 0% when the total number of files is zero and the scan has not completed.
- Returns 100% when the stage is `Completed`, including successful empty library scans.

### Progress Reporting Architecture

The following methods accept an optional `IProgress<ScanProgress>` parameter:

| Method | Responsibility |
|---|---|
| `AsyncLibraryScanService.ScanLibraryAsync()` | Report discovery and forward the progress reporter |
| `LibraryScanOrchestrationService.ProcessLibraryAsync()` | Forward the progress reporter to the synchronous orchestration method |
| `LibraryScanOrchestrationService.ProcessLibrary()` | Report reconciliation, karaoke synchronisation and completion |
| `IncrementalScanService.ProcessFiles()` | Report initial processing and individual file progress |

The same progress reporter is forwarded through each service layer.

The parameter defaults to `null`, allowing existing callers to continue using the scanning services without receiving progress notifications.

### Incremental File Processing

`IncrementalScanService.ProcessFiles()` materialises the supplied file paths into a list before processing begins, allowing the total number of files to be determined without enumerating the original collection twice.

An initial processing notification is reported before entering the file processing loop.

Subsequent notifications are reported from a `finally` block after each file attempt. This ensures progress reporting also occurs when files are skipped or encounter handled failures.

Files contributing towards processing progress include:

- Newly discovered files.
- Modified files.
- Unchanged files.
- Files that fail metadata extraction.
- Files that encounter handled filesystem exceptions.

The existing `IncrementalScanSummary.Total` property provides the processed-file counter.

Processing progress represents attempted files rather than successfully persisted tracks.

### Orchestration Progress

`LibraryScanOrchestrationService` reports reconciliation before incremental file processing begins.

For karaoke sources, only MP3 files contribute towards the processing total. CDG companion files are managed separately and do not inflate the track count.

After incremental processing, karaoke sources report the `Synchronizing` stage before companion relationships are synchronised.

The `Completed` stage is reported after all required orchestration operations have finished without an unhandled exception.

Individual file failures may still be recorded in the returned scan summary.

### Progress Reporting Workflow

```mermaid
flowchart TD
    A[Validate library directory] --> B[Report Discovering]
    B --> C[Discover supported files]
    C --> D[Report Reconciling]
    D --> E[Reconcile library]
    E --> F[Report initial Processing progress]
    F --> G[Process files and report progress]
    G --> H{Karaoke source?}
    H -->|Yes| I[Report Synchronizing]
    I --> J[Synchronise companion relationships]
    J --> K[Report Completed]
    H -->|No| K
    K --> L[Return reconciliation and scan results]
```

### Example Usage

A calling application can create a progress reporter and pass it into the asynchronous scanning service.

```csharp
IProgress<ScanProgress> progress =
    new Progress<ScanProgress>(update =>
    {
        Console.WriteLine(
            $"{update.Stage}: {update.PercentageComplete:F1}%");
    });

var (reconciliation, scan) =
    await asyncLibraryScanService.ScanLibraryAsync(
        libraryPath,
        sourceId,
        metadataReader,
        progress: progress);
```

The calling application determines how progress notifications are presented.

The standard `Progress<T>` implementation uses the synchronization context captured when it is created. Without a synchronization context, callbacks are dispatched asynchronously through the ThreadPool.

Awaiting the scanning operation does not necessarily guarantee that all progress callbacks have finished executing.

The scanning services depend only on the `IProgress<T>` interface and do not manage callback scheduling or presentation.

### Testing

Challenge 046 introduces 25 additional automated tests.

| Test Class | Tests |
|---|---:|
| `ScanProgressTests` | 10 |
| `IncrementalScanProgressTests` | 5 |
| `LibraryScanOrchestrationProgressTests` | 5 |
| `AsyncLibraryScanProgressTests` | 5 |
| Total | 25 |

Test coverage includes:

- Percentage calculations and fractional values.
- Empty library completion.
- Progress reporting for new and unchanged files.
- Metadata extraction failures and handled filesystem exceptions.
- Music and karaoke progress reporting sequences.
- MP3-only processing totals for karaoke sources.
- Asynchronous progress forwarding.
- Invalid directory and incomplete discovery protection.
- Compatibility when no progress reporter is supplied.

A reusable synchronous `RecordingProgress<T>` helper captures progress notifications deterministically during tests.

Following Challenge 046, the IncrementalScanning test project contains 106 passing tests, and the complete solution contains 453 passing tests.

### Scope and Limitations

- Discovery reports its current stage without individual file discovery percentages.
- Processing percentages represent file attempts rather than elapsed time or estimated remaining duration.
- A processing percentage of 100% does not necessarily indicate that reconciliation, processing and companion synchronisation have all completed.
- Progress reporting does not currently include throttling or notification aggregation for large libraries.
- Cancellation support is deferred to Challenge 047.
- Concurrent scanning using shared service instances is not guaranteed to be safe.

### Demonstration

The [Async Library Scanner Demo](../KaraokeCodingChallenges.AsyncLibraryScanner.Demo/README.md) has been extended to display scanning progress across its three existing demonstration scenarios.

The demo uses `Progress<ScanProgress>` with a dedicated sequential synchronization context to display progress notifications in reporting order and drain pending callbacks before presenting the scan statistics.

The synchronization context remains isolated within the demonstration project.


## Design Decisions

### Fingerprints Rather Than Content Hashes

File size and last-modified timestamps are inexpensive to obtain, but changes that preserve both values will not be detected. For Challenge 041, an unambiguous fingerprint match is sufficient to identify a potential move; a production karaoke application may require stronger identity verification.

### Preserve Existing Track Identifiers

Modified and moved tracks update existing SQLite rows instead of creating duplicates. Missing tracks remain persisted but unavailable.

### Failed-Discovery Protection

An incomplete discovery cannot safely establish which stored files are missing. Failed discoveries therefore do not trigger availability changes. Metadata scanning errors are handled separately from discovery completion.

### Transactional Reconciliation

Availability and move updates are applied together within a transaction. The subsequent incremental scan is a separate phase and is not covered by that reconciliation transaction.

## Testing

The `KaraokeCodingChallenges.IncrementalScanning.Tests` project contains **106 passing tests** covering incremental scanning, reconciliation, filesystem watcher updates, Challenge 044 integration, asynchronous library processing and scan progress reporting.

Test coverage includes:

- File fingerprint generation and change detection.
- Incremental scanning and metadata extraction.
- Missing-file reconciliation and moved-file detection.
- Filesystem watcher event handling and debouncing.
- MP3+CDG pairing and companion relationship synchronisation.
- Transactional karaoke persistence and rollback.
- Asynchronous library discovery and processing coordination.
- Progress percentage calculations and empty library handling.
- Progress notifications for successful, skipped and failed file attempts.
- Music and karaoke scanning stage sequences.
- Asynchronous progress forwarding and optional progress reporting.

Temporary SQLite databases and filesystem files are used for integration tests.

Following Challenge 046, the full solution contains **453 passing tests**, with no failures or skipped tests.

See the test project README for detailed coverage and historical results from earlier challenges.

## Demonstration

`KaraokeCodingChallenges.IncrementalScanning.Demo` demonstrates six passes:

1. Initial scan - add three tracks.
2. Repeat scan - skip three unchanged tracks.
3. Modified scan - update Queen while preserving its ID.
4. Missing file - mark ABBA unavailable while preserving its ID.
5. Moved file - relocate Fleetwood Mac, update its stored path and preserve its ID.
6. Restored file - restore ABBA's availability and rescan its changed contents.

A failed-discovery example confirms no tracks are classified as missing. The demo finishes with three available tracks and their original IDs.

Run from the repository root:

```powershell
dotnet run --project KaraokeCodingChallenges.IncrementalScanning.Demo
```

See the demo README for the full example output.

## Future Improvements

- Introduce user-controlled cancellation for library scanning.
- Measure scanning performance across larger libraries.
- Consider progress notification throttling and aggregation.
- Consider content hashing or confirmation for stronger moved-file identification.
- Improve discovery diagnostics and partial-failure handling.
