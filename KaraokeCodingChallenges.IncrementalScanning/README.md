# Challenges 040–042, 044–049 - Incremental Library Scanning and Integration

Introduces incremental media library scanning, reconciliation and event-driven library updates using filesystem fingerprints and SQLite persistence.

Challenge 040 avoids unnecessary metadata extraction for unchanged files. Challenge 041 reconciles persisted records against completed filesystem discoveries. Challenge 042 extends these capabilities with `FileSystemWatcher` notifications, debouncing and automatic SQLite updates when supported media files change.

Challenge 044 integrates MP3+CDG persistence and companion synchronisation. Challenge 045 introduces asynchronous scanning and orchestration entry points using `Task.Run()` and `async`/`await`. Challenge 046 introduces strongly typed scan progress reporting using `IProgress<ScanProgress>`, allowing callers to receive scanning stage notifications, file counts and processing percentages throughout the asynchronous library scanning workflow.

Challenge 047 introduces cooperative cancellation throughout file discovery, incremental processing, reconciliation and karaoke companion synchronisation, preserving previously committed database changes and supporting recovery through subsequent library scans.

Challenge 048 introduces strongly typed application lifecycle events using delegates and `EventHandler<T>`, allowing independent application components to receive scan initiation, completion, cancellation and failure notifications without introducing presentation dependencies into the scanning services.

Challenge 049 introduces service interfaces for library discovery and scan orchestration, allowing `AsyncLibraryScanService` to depend on explicit service contracts rather than concrete implementations. This reduces coupling, improves isolated testability and prepares the scanning architecture for dependency injection.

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
- `CancellationToken` and `CancellationTokenSource`
- Cooperative cancellation
- Cancellation token propagation
- Optional cancellation parameters
- Cancellation checkpoints
- Cancellation-aware progress reporting
- Handling `OperationCanceledException`
- Preserving committed database operations
- Recovery through incremental scanning
- Deterministic cancellation testing
- Delegates and multicast delegates
- Event declarations and encapsulation
- `EventHandler<T>` and custom event arguments
- Get-only properties and sealed classes
- Publisher and subscriber relationships
- Event subscriptions and unsubscriptions
- Lambda-based event handlers
- Subscription lifetime management using `IDisposable`
- Generic methods and type constraints
- Individual subscriber invocation using `GetInvocationList()`
- Synchronous subscriber exception isolation
- Diagnostic reporting using `System.Diagnostics.Trace`
- Application lifecycle notifications
- Service interfaces and explicit contracts
- Dependency inversion
- Interface-based constructor injection
- Separation of contracts and implementations
- Test doubles and controlled service behaviour
- Isolated service coordination testing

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

Progress reporting is introduced in Challenge 046, followed by cooperative cancellation support in Challenge 047.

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
| `ProcessedFiles` | `int` | Number of files whose processing has finished |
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

Subsequent notifications are reported from a `finally` block when an individual file has finished processing. This ensures progress reporting also occurs when files are skipped or encounter handled failures.

Files contributing towards processing progress include:

- Newly discovered files that have been successfully processed.
- Modified files that have been successfully processed.
- Unchanged files.
- Files that fail metadata extraction.
- Files that encounter handled filesystem exceptions.

Challenge 047 introduces a per-file completion flag to distinguish completed processing from processing interrupted by cancellation.

The existing `IncrementalScanSummary.Total` property provides the processed-file counter.

Files interrupted by cancellation before processing finishes do not increment the processed-file counter and do not generate a completed-file progress notification.

Processing progress represents completed file attempts rather than successfully persisted tracks.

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
- Processing percentages represent completed file attempts rather than elapsed time or estimated remaining duration.
- A processing percentage of 100% does not necessarily indicate that reconciliation, processing and companion synchronisation have all completed.
- Progress reporting does not currently include throttling or notification aggregation for large libraries.
- Concurrent scanning using shared service instances is not guaranteed to be safe.

### Demonstration

The [Async Library Scanner Demo](../KaraokeCodingChallenges.AsyncLibraryScanner.Demo/README.md) has been extended to display scanning progress across its three existing demonstration scenarios.

The demo uses `Progress<ScanProgress>` with a dedicated sequential synchronization context to display progress notifications in reporting order and drain pending callbacks before presenting the scan statistics.

The synchronization context remains isolated within the demonstration project.

## Challenge 047 - Cancellation Support

Challenge 047 introduces cooperative cancellation throughout the synchronous and asynchronous library scanning workflow.

Cancellation allows a calling application to request that scanning stops without forcibly interrupting active operations or reversing previously committed database changes.

The existing scanning, reconciliation, progress reporting and SQLite persistence functionality remains available.

### Cancellation Token Support

The scanning services accept an optional `CancellationToken` parameter that defaults to `default`.

| Method | Cancellation Responsibility |
|---|---|
| `LibraryScannerService.Scan()` | Observe cancellation during synchronous filesystem discovery |
| `LibraryScannerService.ScanAsync()` | Forward cancellation to asynchronous discovery |
| `IncrementalScanService.ProcessFile()` | Observe cancellation during individual file processing |
| `IncrementalScanService.ProcessFiles()` | Observe cancellation throughout batch processing |
| `LibraryScanOrchestrationService.Reconcile()` | Observe cancellation before reconciliation changes are persisted |
| `LibraryScanOrchestrationService.ProcessLibrary()` | Coordinate cancellation across library processing stages |
| `LibraryScanOrchestrationService.ProcessLibraryAsync()` | Forward cancellation to asynchronous orchestration |
| `AsyncLibraryScanService.ScanLibraryAsync()` | Coordinate cancellation throughout the asynchronous scanning workflow |

Existing callers can omit the cancellation token and continue using the scanning services without modification.

### Cooperative Cancellation

The scanning services observe cancellation requests at explicit checkpoints using:

```csharp
cancellationToken.ThrowIfCancellationRequested();
```

When cancellation has been requested, this throws an `OperationCanceledException`.

Cancellation is cooperative. It does not forcibly terminate a running thread or interrupt an active synchronous filesystem, metadata extraction or database operation.

The calling application owns the `CancellationTokenSource` and determines when cancellation should be requested.

### Cancellation Token Propagation

The same cancellation token is forwarded through the scanning workflow.

```mermaid
flowchart TD
    A[CancellationTokenSource] --> B[AsyncLibraryScanService]
    B --> C[LibraryScannerService.ScanAsync]
    C --> D[LibraryScannerService.Scan]
    B --> E[LibraryScanOrchestrationService.ProcessLibraryAsync]
    E --> F[LibraryScanOrchestrationService.ProcessLibrary]
    F --> G[Library reconciliation]
    F --> H[IncrementalScanService.ProcessFiles]
    H --> I[Individual file processing]
    F --> J[CDG relationship synchronisation]
```

Each service observes cancellation at checkpoints appropriate to its responsibilities.

The asynchronous entry points also forward the cancellation token to `Task.Run()`.

This allows cancellation to prevent scheduled work from starting while allowing running operations to observe cancellation through their synchronous implementations.

### Filesystem Discovery Cancellation

`LibraryScannerService` uses `Directory.EnumerateFiles()` instead of `Directory.GetFiles()`.

Incremental enumeration allows cancellation to be observed between discovered files.

Cancellation checkpoints are evaluated before directory validation, during enumeration and before returning the discovered paths.

Cancelled discovery throws an exception rather than returning a partially discovered collection.

The asynchronous coordinator does not proceed to reconciliation when discovery is cancelled.

This protects existing database records from incorrect missing-track classification based on incomplete discovery results.

### Individual File Cancellation

`IncrementalScanService.ProcessFile()` accepts an optional cancellation token.

Cancellation checkpoints are evaluated:

- Before file processing begins.
- After retrieving the current filesystem fingerprint.
- After determining the file change status.
- Before metadata extraction.
- After metadata extraction.
- After rechecking the filesystem fingerprint and before persistence.

New and modified files are persisted only after the existing metadata and fingerprint validation requirements have been satisfied.

If cancellation is observed before persistence begins, the pending track insert or update is not performed.

Previously persisted records remain unchanged when a rescan is cancelled before persistence.

An active persistence operation is allowed to complete rather than being forcibly interrupted.

### Batch Processing Cancellation

`IncrementalScanService.ProcessFiles()` forwards the cancellation token through the batch processing workflow.

Cancellation checkpoints are evaluated before processing begins, after materialising the file paths, between individual files and after the processing loop.

Cancellation stops outstanding file processing while preserving completed database operations.

The method does not catch `OperationCanceledException` as an ordinary per-file failure.

Cancellation propagates to the calling service instead of returning an incomplete `IncrementalScanSummary`.

### Cancellation-Aware Progress Reporting

Challenge 047 extends the existing progress reporting behaviour with a per-file completion flag.

The flag identifies whether the current file has finished processing before the `finally` block updates the scan summary and reports progress.

Completed file attempts include:

- Successfully persisted new files.
- Successfully updated files.
- Unchanged files that have been skipped.
- Files that encounter metadata extraction failures.
- Files that encounter handled filesystem exceptions.

Files interrupted by cancellation before processing finishes are not counted as processed.

Previously completed progress notifications remain valid.

The processing percentage therefore represents completed file attempts rather than the number of files that have merely started processing.

### Reconciliation Cancellation

`LibraryScanOrchestrationService.Reconcile()` observes cancellation throughout the reconciliation preparation workflow.

Cancellation checkpoints are evaluated:

- Before loading stored tracks.
- After retrieving stored tracks.
- During fingerprint collection for newly discovered paths.
- After fingerprint collection.
- After calculating the reconciliation result and before applying it.

Cancellation observed before reconciliation persistence prevents the pending database changes from being applied.

Existing track availability and stored paths remain unchanged.

If reconciliation has already been committed before cancellation is observed, those completed changes are retained.

Reconciliation and incremental scanning remain separate persistence phases rather than one shared transaction.

### Karaoke Companion Synchronisation

The orchestration service forwards cancellation into the CDG relationship synchronisation workflow.

Cancellation checkpoints are evaluated around pairing operations, track lookups, existing relationship lookups and between relationship updates.

Cancellation can prevent outstanding CDG relationship creation or removal.

Completed relationship upserts and deletions remain committed.

Track metadata and CDG relationships persisted through the existing transactional MP3+CDG workflow continue to use their established transaction boundaries.

Cancellation does not introduce a separate rollback mechanism for completed transactions.

A subsequent library scan can synchronise outstanding CDG relationships without extracting metadata again for unchanged MP3 files.

### Asynchronous Orchestration

`AsyncLibraryScanService.ScanLibraryAsync()` coordinates cancellation across discovery and processing.

The coordinator:

1. Checks cancellation before validating the library directory.
2. Reports the `Discovering` stage.
3. Checks cancellation before starting filesystem discovery.
4. Awaits cancellable filesystem discovery.
5. Checks cancellation before starting orchestration.
6. Awaits cancellable reconciliation and incremental processing.
7. Returns the reconciliation result and scan summary when the workflow completes.

`LibraryScanOrchestrationService.ProcessLibrary()` checks cancellation around its major processing stages and progress notifications.

For karaoke scans, cancellation is also observed before and during companion relationship synchronisation.

### Completion Boundary

The orchestration service evaluates its final cancellation checkpoint before reporting `ScanStage.Completed`.

Once this checkpoint has been passed, the workflow returns its completed results without performing another cancellation check.

A cancellation request made after this boundary does not convert a successfully completed scan into a cancelled operation.

A cancelled scan does not report the `Completed` stage.

A processing percentage of 100% alone does not guarantee successful workflow completion.

### Cancellation and Database Consistency

Cancellation preserves previously committed database changes.

| Cancellation Point | Expected Behaviour |
|---|---|
| Before discovery | No scanning or reconciliation changes |
| During discovery | No incomplete discovery result returned |
| Before reconciliation persistence | Existing availability and paths preserved |
| After reconciliation persistence | Committed reconciliation changes retained |
| Before individual track persistence | Pending track insert or update prevented |
| After individual track persistence | Completed track retained |
| During CDG synchronisation | Completed relationship changes retained |
| After the final completion boundary | Successful scan results returned |

Cancellation does not roll back the entire library scan.

Existing database transaction boundaries remain responsible for maintaining consistency within individual persistence operations.

### Restarting a Cancelled Scan

A cancelled operation does not return a partial reconciliation result or scan summary.

The calling application can inspect persisted database records to determine which changes were completed.

To restart scanning, the application creates a fresh `CancellationTokenSource` and invokes the existing scanning workflow again.

Previously completed files are recognised through their stored filesystem fingerprints and are skipped when unchanged.

Outstanding new or modified files are processed normally.

Recovery therefore uses the existing incremental scanning architecture rather than requiring a separate scan checkpoint or suspended-task recovery mechanism.

### Example Usage

A calling application can supply both a progress reporter and a cancellation token.

```csharp
using CancellationTokenSource cancellationTokenSource = new();

IProgress<ScanProgress> progress =
    new Progress<ScanProgress>(update =>
    {
        Console.WriteLine(
            $"{update.Stage}: {update.PercentageComplete:F1}%");
    });

try
{
    var (reconciliation, scan) =
        await asyncLibraryScanService.ScanLibraryAsync(
            libraryPath,
            sourceId,
            metadataReader,
            progress: progress,
            cancellationToken: cancellationTokenSource.Token);

    Console.WriteLine($"Processed files: {scan.Total}");
}
catch (OperationCanceledException)
    when (cancellationTokenSource.IsCancellationRequested)
{
    Console.WriteLine("Library scan cancelled.");
    Console.WriteLine("Completed database changes have been retained.");
}
```

The calling application can request cancellation by invoking `cancellationTokenSource.Cancel()` from an appropriate event or callback.

A graphical application could associate this operation with a Cancel button.

The scanning services remain independent of the calling application's presentation framework.

### Testing

Challenge 047 introduces 40 additional automated tests across the LibraryScanner and IncrementalScanning test projects.

| Test Group | Tests |
|---|---:|
| Library scanner cancellation | 4 |
| Individual file cancellation | 5 |
| Batch processing cancellation | 6 |
| Cancellation and progress reporting | 6 |
| Reconciliation and database consistency | 6 |
| CDG relationship synchronisation | 6 |
| End-to-end asynchronous cancellation | 7 |
| Total | 40 |

Of these, 36 tests belong to the IncrementalScanning test project.

The new IncrementalScanning cancellation test classes are:

| Test Class | Tests |
|---|---:|
| `IncrementalScanCancellationTests` | 17 |
| `LibraryScanOrchestrationCancellationTests` | 19 |
| Total | 36 |

Cancellation tests use deterministic cancellation triggers, synchronous progress callbacks, simulated metadata readers, repository decorators and temporary SQLite databases.

Test coverage includes:

- Pre-cancelled synchronous and asynchronous operations.
- Cancellation during individual file processing.
- Preservation of completed batch processing.
- Accurate progress reporting following cancellation.
- Reconciliation persistence boundaries.
- Preservation of committed CDG relationship changes.
- Recovery following cancelled synchronisation.
- Asynchronous task cancellation.
- Successful completion following late cancellation requests.
- Restarting cancelled scans without unnecessary metadata extraction.

Following Challenge 047, the IncrementalScanning test project contains 142 passing tests, and the complete solution contains 493 passing tests.

### Scope and Limitations

- Cancellation is cooperative and is observed at explicit checkpoints.
- Active synchronous filesystem, metadata extraction and database operations are not forcibly interrupted.
- Cancelled scans do not return partial scan summaries.
- Restarting a scan performs a new discovery and reconciliation pass.
- Cancellation is not a mechanism for rolling back previously committed database changes.
- Cancellation during active filesystem enumeration, internal reconciliation calculations and active SQLite transactions is not directly covered by deterministic automated tests.
- Concurrent scanning using shared service instances is not guaranteed to be safe.
- Cancellation support applies to the library scanning workflow and does not introduce a shared cancellation mechanism for filesystem watcher operations.
- Interactive cancellation through a graphical interface remains outside the current challenge scope.

### Demonstration

The [Async Library Scanner Demo](../KaraokeCodingChallenges.AsyncLibraryScanner.Demo/README.md) has been extended with two additional scenarios:

1. Cancel an asynchronous scan after the first new track has been successfully persisted.
2. Restart the scan with a fresh cancellation token and process the outstanding files.

The demonstration uses `SynchronousScanProgress` to request cancellation deterministically without relying on asynchronous callback timing or filesystem enumeration order.

The cancelled scan preserves one newly persisted track. The restarted scan adds the two remaining new tracks and skips previously completed files.

All five demonstration scenarios were executed successfully.

Run from the repository root:

```powershell
dotnet run --project KaraokeCodingChallenges.AsyncLibraryScanner.Demo
```

## Challenge 048 - Application Events & Delegates

Challenge 048 extends the asynchronous library scanning workflow with strongly typed application lifecycle events.

Independent application components can subscribe to scanning notifications without introducing dependencies between the scanning services and the calling application's presentation framework.

### Application Lifecycle Events

`AsyncLibraryScanService` exposes four public events using nullable `EventHandler<T>` delegates.

| Event | Event Arguments | Description |
|---|---|---|
| `ScanStarted` | `ScanStartedEventArgs` | Indicates that a scan has been attempted |
| `ScanCompleted` | `ScanCompletedEventArgs` | Indicates successful workflow completion |
| `ScanCancelled` | `ScanCancelledEventArgs` | Indicates cooperative cancellation |
| `ScanFailed` | `ScanFailedEventArgs` | Indicates an unexpected workflow failure |

The `event` keyword allows external components to subscribe and unsubscribe while retaining control over event invocation within the publishing service.

Existing callers can continue using the scanning service without registering event subscribers.

### Event Argument Models

The `Events` namespace contains four sealed classes derived from `EventArgs`.

Each class exposes get-only properties initialised through its constructor.

| Event Argument Class | Properties |
|---|---|
| `ScanStartedEventArgs` | `FolderPath`, `SourceId`, `IsKaraoke` |
| `ScanCompletedEventArgs` | `FolderPath`, `SourceId`, `Reconciliation`, `Scan` |
| `ScanCancelledEventArgs` | `FolderPath`, `SourceId` |
| `ScanFailedEventArgs` | `FolderPath`, `SourceId`, `Exception` |

The completed event reuses the existing `LibraryReconciliationResult` and `IncrementalScanSummary` objects returned by the scanning workflow.

The failed event retains the original exception, allowing subscribers to access its type, message and stack trace.

Cancelled events do not expose partial scan results.

Get-only properties prevent reassignment of event argument properties but do not make referenced result objects immutable.

### Event Lifecycle

The `ScanStarted` event is raised before the initial cancellation checkpoint and directory validation.

This ensures that attempted scans using an already-cancelled token or an unavailable directory still produce lifecycle notifications.

```mermaid
flowchart TD
    A[ScanLibraryAsync] --> B[Raise ScanStarted]
    B --> C[Execute scanning workflow]
    C --> D{Scan outcome}
    D -->|Successful| E[Raise ScanCompleted]
    D -->|Cancelled| F[Raise ScanCancelled]
    D -->|Failed| G[Raise ScanFailed]
    E --> H[Return scan results]
    F --> I[Rethrow cancellation exception]
    G --> J[Rethrow original exception]
```

Under normal diagnostic operation, each scan attempt produces a started event followed by one terminal lifecycle event.

A successful workflow may still contain handled individual file failures within its scan summary.

### Cancellation and Exception Propagation

The asynchronous scanning service uses a dedicated exception handler with an exception filter to distinguish cooperative cancellation from unexpected failures.

```csharp
catch (OperationCanceledException)
    when (cancellationToken.IsCancellationRequested)
{
    RaiseEvent(
        ScanCancelled,
        new ScanCancelledEventArgs(folderPath, sourceId));

    throw;
}
catch (Exception ex)
{
    RaiseEvent(
        ScanFailed,
        new ScanFailedEventArgs(folderPath, sourceId, ex));

    throw;
}
```

An `OperationCanceledException` encountered when the supplied cancellation token has not been cancelled follows the failure path.

The exception filter checks the supplied token's cancellation state rather than verifying the identity of the token associated with the exception.

Both exception handlers rethrow the original exception.

Application events supplement the existing exception propagation behaviour rather than replacing it.

Previously committed database changes remain intact, following the cancellation and transaction boundaries established in earlier challenges.

### Generic Event Invocation

The scanning service introduces a private generic `RaiseEvent<TEventArgs>()` method.

The method:

- Accepts a nullable `EventHandler<TEventArgs>` delegate.
- Accepts strongly typed event arguments.
- Uses a generic constraint requiring `TEventArgs` to derive from `EventArgs`.
- Returns immediately when no subscribers are registered.
- Retrieves individual subscribers using `GetInvocationList()`.
- Invokes each subscriber within an independent exception-handling boundary.
- Reports subscriber exceptions using `System.Diagnostics.Trace.TraceError()`.

Standard multicast delegate invocation stops when a subscriber throws an unhandled exception.

Individual invocation allows subsequent synchronous subscribers to continue receiving notifications when an earlier subscriber throws, provided diagnostic reporting succeeds.

Subscriber exceptions are treated separately from scanning exceptions.

A subscriber failure should not prevent scanning, incorrectly classify a completed scan as failed or replace an original scanning or cancellation exception.

### Event Subscriptions

Calling applications can register independent event handlers using the `+=` operator.

```csharp
EventHandler<ScanCompletedEventArgs> completionHandler =
    (_, e) => Console.WriteLine(
        $"Source {e.SourceId}: {e.Scan.Total} files processed.");

asyncLibraryScanService.ScanCompleted += completionHandler;

try
{
    await asyncLibraryScanService.ScanLibraryAsync(
        libraryPath,
        sourceId,
        metadataReader);
}
finally
{
    asyncLibraryScanService.ScanCompleted -= completionHandler;
}
```

Multiple subscribers receive notifications in registration order.

Removing one subscriber does not affect other registered handlers.

Subscribers are responsible for managing their subscription lifetimes, particularly when subscribing to long-lived services.

The demonstration project uses an `IDisposable` subscriber class to automatically remove its event subscriptions when disposed.

### Events, Progress Reporting and Cancellation

Application events complement the existing progress reporting and cancellation mechanisms.

| Mechanism | Responsibility |
|---|---|
| `IProgress<ScanProgress>` | Report operation-specific scanning progress |
| `EventHandler<T>` | Publish application lifecycle notifications |
| `CancellationToken` | Request and observe cooperative cancellation |

Application event handlers execute synchronously on the thread raising the event.

Standard `Progress<ScanProgress>` callbacks may be queued for asynchronous execution.

Consequently, the ordering of application events relative to progress callbacks is not guaranteed.

A completed event may be received before pending progress callbacks have finished executing.

The scanning service does not automatically marshal event notifications onto a graphical interface thread.

### Testing

Challenge 048 introduces 16 additional automated tests in `AsyncLibraryScanEventTests`.

| Test Group | Tests |
|---|---:|
| Lifecycle events | 5 |
| Event arguments and publisher identity | 5 |
| Subscription behaviour | 2 |
| Subscriber exception isolation | 4 |
| Total | 16 |

The tests verify:

- Successful and empty-library scan lifecycle notifications.
- Cancellation before scanning and during file processing.
- Missing-directory failure notifications.
- Correct event arguments and publisher identity.
- Preservation of original result and exception objects.
- Multiple subscriber invocation in registration order.
- Selective event unsubscription.
- Subscriber exception isolation across all four lifecycle events.
- Preservation of successful, cancelled and failed scan outcomes.
- Continued SQLite persistence and database consistency.

Tests use temporary library directories, isolated SQLite databases, simulated metadata readers and synchronous progress callbacks.

Following Challenge 048, the IncrementalScanning test project contains 158 passing tests, and the complete solution contains 509 passing tests.

### Scope and Limitations

- Event handlers execute synchronously, so slow subscribers may delay the scanning workflow.
- Exceptions raised asynchronously by `async void` event handlers are not isolated by the generic event invocation method.
- Exceptions thrown by diagnostic trace listeners are not independently isolated.
- Completed event arguments expose the original result objects rather than immutable snapshots.
- Application events do not automatically marshal notifications onto a graphical interface thread.
- Ordering between application events and asynchronous progress callbacks is not guaranteed.
- The scanning service does not validate the relationship between the supplied folder path and library source ID.
- Concurrent scanning using shared service instances is not guaranteed to be safe.
- A global application event bus and graphical interface integration remain outside the current challenge scope.

### Demonstration

The [Async Library Scanner Demo](../KaraokeCodingChallenges.AsyncLibraryScanner.Demo/README.md) introduces `ScanEventSubscriber` to display strongly typed lifecycle notifications.

The demonstration extends the existing five scanning scenarios with:

1. A missing-directory scan that raises a failure event and propagates the expected exception.
2. A scan with multiple completion event subscribers.
3. A scan following removal of the additional completion event subscriber.

All eight demonstration scenarios were executed successfully.

Run from the repository root:

```powershell
dotnet run --project KaraokeCodingChallenges.AsyncLibraryScanner.Demo
```

## Challenge 049 - Service Interfaces

Challenge 049 introduces interface-based dependencies within the asynchronous library scanning workflow.

The existing scanning services retain their responsibilities and implementation behaviour while exposing explicit contracts to their consumers.

### Service Contracts

Two interfaces define the operations required for library discovery and orchestration.

| Interface | Implementation | Responsibility |
|---|---|---|
| `ILibraryScannerService` | `LibraryScannerService` | Discover supported media files synchronously or asynchronously |
| `ILibraryScanOrchestrationService` | `LibraryScanOrchestrationService` | Coordinate library reconciliation and incremental processing |

`ILibraryScannerService` is defined within the LibraryScanner project, while `ILibraryScanOrchestrationService` is defined within the IncrementalScanning project.

### ILibraryScanOrchestrationService

The orchestration interface exposes three existing operations.

| Method | Responsibility |
|---|---|
| `Reconcile()` | Reconcile persisted library records against discovered file paths |
| `ProcessLibrary()` | Execute synchronous reconciliation and incremental processing |
| `ProcessLibraryAsync()` | Execute asynchronous reconciliation and incremental processing |

The interface preserves the existing method signatures, result types, metadata reader dependencies, optional progress reporting and cancellation support.

Internal orchestration implementation details remain within the concrete service.

### Interface-Based Constructor Injection

`AsyncLibraryScanService` previously received concrete service implementations through its constructor.

Challenge 049 replaces these concrete dependencies with their corresponding interfaces.

```csharp
private readonly ILibraryScannerService _scanner;
private readonly ILibraryScanOrchestrationService _orchestrationService;

public AsyncLibraryScanService(
    ILibraryScannerService scanner,
    ILibraryScanOrchestrationService orchestrationService)
{
    _scanner = scanner;
    _orchestrationService = orchestrationService;
}
```

The scanning coordinator continues to receive its dependencies externally but no longer requires specific implementations.

### Dependency Relationships

```mermaid
flowchart TD
    A[AsyncLibraryScanService] --> B[ILibraryScannerService]
    A --> C[ILibraryScanOrchestrationService]
    D[LibraryScannerService] -. implements .-> B
    E[LibraryScanOrchestrationService] -. implements .-> C
```

The coordinator depends on service abstractions while the concrete implementations fulfil those contracts.

Alternative implementations can be supplied without modifying the coordinator, provided they satisfy the relevant interface.

### Preserving Existing Behaviour

The introduction of service interfaces does not change the existing scanning workflow.

The asynchronous coordinator continues to:

- Validate the supplied library directory.
- Discover supported media files asynchronously.
- Forward discovered paths to the orchestration service.
- Forward metadata readers, progress reporters and cancellation tokens.
- Return reconciliation and incremental scan results.
- Publish application lifecycle events.
- Propagate cancellation and scanning exceptions.

Failed or cancelled discovery continues to prevent subsequent orchestration from processing incomplete discovery results.

### Isolated Service Testing

Interface-based constructor injection allows controlled test doubles to replace the concrete scanning dependencies.

Challenge 049 introduces two test doubles within the IncrementalScanning test project.

| Test Double | Responsibility |
|---|---|
| `FakeLibraryScannerService` | Return predefined file paths or simulate a discovery failure |
| `FakeLibraryScanOrchestrationService` | Return predefined scan results and record supplied arguments |

These test doubles allow the coordinator to be tested without performing actual file discovery, metadata extraction or SQLite persistence.

An existing temporary directory is supplied to satisfy the coordinator's directory validation requirement.

The existing unit and integration tests remain in place to verify the behaviour of the concrete implementations.

### Testing

Challenge 049 introduces four additional automated tests within `AsyncLibraryScanServiceInterfaceTests`.

| Test Scenario | Expected Behaviour |
|---|---|
| Successful scan using test doubles | Returns the expected reconciliation and scan results |
| Dependency argument forwarding | Supplies the expected parameters to both dependencies |
| Discovery failure | Propagates the original exception without invoking orchestration |
| Pre-cancelled scan | Propagates cancellation without invoking either dependency |

Following Challenge 049, the IncrementalScanning test project contains 162 passing tests, and the complete solution contains 513 passing tests.

### Demonstration

The [Async Library Scanner Demo](../KaraokeCodingChallenges.AsyncLibraryScanner.Demo/README.md) declares its scanner and orchestration dependencies using their interfaces while continuing to instantiate the existing concrete implementations.

All eight existing demonstration scenarios were executed successfully following the introduction of service interfaces.

### Scope and Limitations

- Service interfaces are introduced where they provide meaningful abstraction boundaries.
- Concrete implementations continue to be constructed manually by the calling application.
- Existing service responsibilities and scanning behaviour remain unchanged.
- The asynchronous coordinator still performs directory validation directly.
- Interface-based dependencies do not automatically make service implementations thread-safe.
- Dependency injection containers, service registration and lifetime management remain outside the current challenge scope.

## Design Decisions

### Fingerprints Rather Than Content Hashes

File size and last-modified timestamps are inexpensive to obtain, but changes that preserve both values will not be detected. For Challenge 041, an unambiguous fingerprint match is sufficient to identify a potential move; a production karaoke application may require stronger identity verification.

### Preserve Existing Track Identifiers

Modified and moved tracks update existing SQLite rows instead of creating duplicates. Missing tracks remain persisted but unavailable.

### Failed-Discovery Protection

An incomplete discovery cannot safely establish which stored files are missing. Failed discoveries therefore do not trigger availability changes. Metadata scanning errors are handled separately from discovery completion.

### Transactional Reconciliation

Availability and move updates are applied together within a transaction. The subsequent incremental scan is a separate phase and is not covered by that reconciliation transaction.

### Cooperative Cancellation Rather Than Forced Interruption

Cancellation is observed at explicit checkpoints throughout the scanning workflow. Active synchronous operations are allowed to finish before cancellation is observed at the next appropriate boundary.

### Preserve Completed Work

Previously committed reconciliation changes, track persistence operations and CDG relationship updates remain intact when scanning is cancelled.

Cancellation stops outstanding work rather than reversing completed database operations.

### Recovery Through Incremental Scanning

Cancelled scans can be restarted using a fresh cancellation token. Existing filesystem fingerprints allow previously completed files to be skipped without requiring separate scan checkpoint persistence.

### Strongly Typed Application Events

Application lifecycle notifications use `EventHandler<T>` and dedicated event argument classes rather than untyped messages.

This allows independent subscribers to receive meaningful scanning information while keeping the scanning services independent of presentation logic.

### Separate Lifecycle Events and Progress Reporting

Application events communicate meaningful workflow state changes, while `IProgress<ScanProgress>` reports ongoing scanning progress.

Both mechanisms remain available without replacing the existing cancellation or exception propagation behaviour.

### Isolate Subscriber Exceptions

Application lifecycle events are notifications rather than operations that determine the scan outcome.

Individual synchronous subscriber invocation allows failures to be reported through diagnostics while subsequent subscribers continue receiving notifications, provided diagnostic reporting succeeds.

### Explicit Subscription Lifetime Management

Subscribers are responsible for removing subscriptions when notifications are no longer required.

The demonstration uses `IDisposable` to manage subscriptions without introducing presentation-specific dependencies into the production scanning services.

### Depend on Service Abstractions

The asynchronous scanning coordinator depends on explicit service interfaces rather than concrete service implementations.

This reduces coupling and allows alternative implementations to be supplied without modifying the coordinator.

Interfaces are introduced selectively where they provide meaningful abstraction boundaries, rather than requiring every class to implement an interface.

### Separate Coordination Tests from Integration Tests

Controlled test doubles allow orchestration behaviour, argument forwarding and failure propagation to be verified independently of the underlying scanning and persistence implementations.

Existing integration tests continue to verify real filesystem and SQLite behaviour.

## Testing

The `KaraokeCodingChallenges.IncrementalScanning.Tests` project contains **162 passing tests** covering incremental scanning, reconciliation, filesystem watcher updates, Challenge 044 integration, asynchronous library processing, scan progress reporting, cancellation support, application lifecycle events and interface-based service coordination.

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
- Individual and batch processing cancellation.
- Cancellation-aware progress reporting.
- Reconciliation cancellation and database consistency.
- CDG relationship synchronisation cancellation.
- End-to-end asynchronous cancellation and recovery.
- Successful completion following late cancellation requests.
- Application lifecycle event ordering.
- Strongly typed event arguments and publisher identity.
- Multiple event subscribers and selective unsubscription.
- Synchronous subscriber exception isolation.
- Preservation of scan outcomes and original exceptions.
- Interface-based service substitution.
- Forwarding arguments to service dependencies.
- Propagation of discovery failures without invoking orchestration.
- Prevention of dependency invocation for pre-cancelled scans.

Temporary SQLite databases and filesystem files are used for integration tests.

### Test Count Progression

| Validation Milestone | IncrementalScanning Tests | Solution Tests |
|---|---:|---:|
| Challenge 045 | 81 | 428 |
| Challenge 046 | 106 | 453 |
| Challenge 047 | 142 | 493 |
| Challenge 048 | 158 | 509 |
| Challenge 049 | 162 | 513 |

Challenge 047 introduces 36 additional IncrementalScanning tests and four additional LibraryScanner tests.

Challenge 048 introduces 16 additional IncrementalScanning tests covering application lifecycle events and subscriber behaviour.

Challenge 049 introduces four additional IncrementalScanning tests covering interface-based service coordination, argument forwarding, discovery failure handling and pre-cancelled operations.

Following Challenge 049, the full solution contains **513 passing tests**, with no failures or skipped tests.

The complete solution builds successfully using .NET 10.

To run the IncrementalScanning tests:

```powershell
dotnet test KaraokeCodingChallenges.IncrementalScanning.Tests
```

To run the complete solution test suite:

```powershell
dotnet test
```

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

The [Async Library Scanner Demo](../KaraokeCodingChallenges.AsyncLibraryScanner.Demo/README.md) demonstrates the extended asynchronous scanning workflow introduced through Challenges 045–049.

Challenge 049 updates the demonstration to use interface-based service declarations while retaining manual construction of the concrete service implementations.

It includes eight scenarios covering initial scanning, unchanged files, missing tracks, cooperative cancellation, scan recovery, directory validation failures, multiple event subscribers and event unsubscription.

Run from the repository root:

```powershell
dotnet run --project KaraokeCodingChallenges.AsyncLibraryScanner.Demo
```

## Future Improvements

- Integrate user-controlled cancellation into a future graphical interface.
- Measure scanning performance across larger libraries.
- Consider progress notification throttling and aggregation.
- Consider content hashing or confirmation for stronger moved-file identification.
- Improve discovery diagnostics and partial-failure handling.
- Expand deterministic cancellation testing around filesystem discovery and persistence boundaries.
- Consider returning structured partial scan information when cancellation occurs.
- Integrate application lifecycle events with a future graphical interface.
- Introduce appropriate graphical interface thread marshalling for application event subscribers.
- Consider structured logging and more resilient subscriber exception diagnostics.
- Consider immutable result snapshots for application event arguments.
- Validate the relationship between registered library source IDs and supplied folder paths.
- Review redundant, outdated and unnecessary code comments across the scanning services.
