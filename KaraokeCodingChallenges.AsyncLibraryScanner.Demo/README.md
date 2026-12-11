# Challenges 045–047 – Async Library Scanner Demo

## Overview

Challenge 045 introduces asynchronous library scanning by combining file discovery with the existing incremental scanning, reconciliation and SQLite persistence workflow.

The demonstration uses `AsyncLibraryScanService` to coordinate asynchronous operations with `async`/`await`, allowing synchronous scanning work to be offloaded through `Task.Run()`.

Challenge 046 extends this workflow with strongly typed progress reporting using `IProgress<ScanProgress>` and `Progress<ScanProgress>`.

Challenge 047 introduces cooperative cancellation using `CancellationToken` and `CancellationTokenSource`, allowing library scans to stop safely while preserving previously committed database changes.

The demo builds upon the persistent library functionality introduced in Challenge 044 without replacing the existing synchronous implementations.

## Features Demonstrated

- **Asynchronous file discovery:** Discover supported media files using `LibraryScannerService.ScanAsync()`.
- **Asynchronous orchestration:** Process discovered files using `LibraryScanOrchestrationService.ProcessLibraryAsync()`.
- **Async coordination:** Use `AsyncLibraryScanService.ScanLibraryAsync()` to execute discovery and processing sequentially.
- **Progress reporting:** Report scanning stages, file counts, filenames and processing percentages using `IProgress<ScanProgress>`.
- **Ordered progress callbacks:** Use a dedicated synchronization context to display progress notifications sequentially.
- **Incremental scanning:** Skip unchanged files using stored filesystem fingerprints.
- **SQLite persistence:** Save discovered media tracks and preserve existing records across scans.
- **Library reconciliation:** Identify missing files and mark their records unavailable rather than deleting them.
- **Metadata extraction:** Use a simulated metadata reader to verify that unchanged files are not processed unnecessarily.
- **Cooperative cancellation:** Request cancellation throughout the scanning workflow using a shared cancellation token.
- **Deterministic cancellation:** Use synchronous progress callbacks to request cancellation after a new track has been successfully persisted.
- **Database consistency:** Preserve previously committed database changes when a scan is cancelled.
- **Scan recovery:** Restart a cancelled scan using a fresh cancellation token and process outstanding files without repeating completed metadata extraction.

## Demo Library

The application creates a temporary music library and SQLite database.

```text
karaoke-async-demo-<unique-id>/
├── library.db
└── Music/
    ├── Queen.mp3
    └── Muse.mp3
```

The MP3 files contain placeholder text rather than real audio data.

`AsyncDemoMetadataReader` supplies predictable metadata derived from filenames and counts metadata extraction requests.

During the cancellation demonstration, three additional simulated MP3 files are introduced:

- `Oasis.mp3`
- `Blur.mp3`
- `Coldplay.mp3`

The temporary directory is removed when the demonstration finishes.

## Demo Scenarios

The demonstration performs five asynchronous scanning passes.

| Pass | Scenario | Expected Behaviour |
|---|---|---|
| 1 | Initial library scan | Discover and persist two new MP3 tracks |
| 2 | Repeat scan | Skip both unchanged tracks without additional metadata extraction |
| 3 | Missing track | Mark Muse unavailable while preserving its SQLite record |
| 4 | Cancelled scan | Cancel after persisting one new track while preserving completed database changes |
| 5 | Restarted scan | Process outstanding files and skip previously completed tracks |

### Pass 1 – Initial Scan

The scanner discovers `Queen.mp3` and `Muse.mp3`.

Both files are new, so the incremental scanning service extracts their metadata and persists two track records.

Progress notifications report discovery, reconciliation, individual file processing and completion.

**Expected result:** Two added tracks, zero failures and two metadata reads.

### Pass 2 – Unchanged Files

The same library is scanned again without modifying either file.

Both filesystem fingerprints match their persisted values, so metadata extraction is skipped.

Unchanged files still contribute towards the processing percentage.

**Expected result:** Two skipped tracks and no additional metadata reads.

The SQLite database continues to contain two track records.

### Pass 3 – Missing Track

The demo deletes `Muse.mp3` and scans the library again.

The scanner discovers the remaining Queen track, while reconciliation identifies Muse as missing.

Muse's SQLite record is retained but marked unavailable using `IsAvailable = false`.

Progress reporting reflects the remaining file rather than the total number of stored database records.

**Expected result:** One skipped track, one missing track and no additional metadata reads.

At this stage, the database contains two stored tracks, of which one is available.

### Pass 4 – Cancellation

The demo adds three new simulated MP3 files to the library.

A `CancellationTokenSource` supplies a cancellation token to the asynchronous scanning workflow.

The demo uses `SynchronousScanProgress` to inspect processing notifications immediately.

Once the first new track has been successfully persisted, the progress callback requests cancellation.

The scanning workflow observes the cancellation request and throws an `OperationCanceledException`, which is handled by the console application.

Previously committed database changes remain intact.

**Expected result:** One new track persisted, two new tracks outstanding and three cumulative metadata reads.

The database contains three stored tracks, of which two are available.

No completed-stage notification is reported for the cancelled scan.

### Pass 5 – Restart After Cancellation

The demo creates a fresh `CancellationTokenSource` and restarts the asynchronous scanning workflow.

The existing SQLite database and filesystem fingerprints are reused.

The previously persisted new track and the unchanged Queen track are skipped, while the two outstanding files are processed normally.

**Expected result:** Two added tracks, two skipped tracks, zero failures and two additional metadata reads.

The final database contains five stored tracks, of which four are available.

Muse remains unavailable.

## Running the Demo

From the repository root:

```powershell
dotnet run --project KaraokeCodingChallenges.AsyncLibraryScanner.Demo
```

The project targets .NET 10.

No external media files, configured music libraries or existing SQLite database are required.

## Expected Results

| Statistic | Initial Scan | Unchanged Scan | Missing Track | Cancelled Scan | Restarted Scan |
|---|---:|---:|---:|---:|---:|
| Files discovered | 2 | 2 | 1 | 4 | 4 |
| Added | 2 | 0 | 0 | 1* | 2 |
| Updated | 0 | 0 | 0 | 0* | 0 |
| Skipped | 0 | 2 | 1 | 0–1* | 2 |
| Failed | 0 | 0 | 0 | 0* | 0 |
| Missing tracks | 0 | 0 | 1 | 1* | 1 |
| Metadata reads (cumulative) | 2 | 2 | 2 | 3 | 5 |
| Stored tracks | 2 | 2 | 2 | 3 | 5 |
| Available tracks | 2 | 2 | 1 | 2 | 4 |
| Unavailable tracks | 0 | 0 | 1 | 1 | 1 |
| Final progress | 100% | 100% | 100% | 25–50% | 100% |
| Outcome | Completed | Completed | Completed | Cancelled | Completed |

\* The cancelled scan does not return a reconciliation result or scan summary. These values represent expected work completed before cancellation.

### Example Progress Output

```text
Initial Scan
------------
Discovering media files...
Reconciling library (2 file(s))...
Processing 2 file(s)...
[50.0%] 1/2 - Muse.mp3
[100.0%] 2/2 - Queen.mp3
Library scan completed (100%).
Total:          2
Added:          2
Updated:        0
Skipped:        0
Failed:         0
Missing tracks: 0
Metadata reads: 2
```

Individual filenames may appear in a different order depending on filesystem discovery.

### Example Cancellation Output

```text
Fourth Scan - Cancellation
--------------------------
Discovering media files...
Reconciling library (4 file(s))...
Processing 4 file(s)...
[25.0%] 1/4 - Blur.mp3
Requesting cancellation after first new track...

Library scan cancelled.
Completed database changes have been retained.

Metadata reads:       3
Stored tracks:        3
Available tracks:     2
Unavailable tracks:   1
New tracks persisted: 1
New tracks remaining: 2

Stored tracks:
Muse.mp3 - Unavailable
Queen.mp3 - Available
Blur.mp3 - Available
```

The file that triggers cancellation and the processing percentage may vary depending on filesystem discovery order.

Cancellation is triggered only after one of the newly introduced tracks has been successfully persisted.

### Example Recovery Output

```text
Fifth Scan - Restart After Cancellation
---------------------------------------
Discovering media files...
Reconciling library (4 file(s))...
Processing 4 file(s)...
[25.0%] 1/4 - Blur.mp3
[50.0%] 2/4 - Coldplay.mp3
[75.0%] 3/4 - Oasis.mp3
[100.0%] 4/4 - Queen.mp3
Library scan completed (100%).
Total:          4
Added:          2
Updated:        0
Skipped:        2
Failed:         0
Missing tracks: 1

Metadata reads:       5
Additional reads:     2
Stored tracks:        5
Available tracks:     4
Unavailable tracks:   1
New tracks persisted: 3
New tracks remaining: 0
```

### Final Database State

| Track | Availability |
|---|---|
| Queen.mp3 | Available |
| Muse.mp3 | Unavailable |
| Blur.mp3 | Available |
| Coldplay.mp3 | Available |
| Oasis.mp3 | Available |

This confirms that cancellation does not remove previously committed records and that restarting a scan processes outstanding files without repeating completed metadata extraction.

## Asynchronous Workflow

The demo uses the following sequence:

1. `AsyncLibraryScanService.ScanLibraryAsync()` checks cancellation, validates the library directory and reports the discovery stage.
2. `LibraryScannerService.ScanAsync()` discovers supported files.
3. `LibraryScanOrchestrationService.ProcessLibraryAsync()` performs reconciliation, incremental scanning and persistence while forwarding the progress reporter and cancellation token.
4. The coordinator awaits the processing result and returns the reconciliation result and scan summary if the workflow completes successfully.
5. When queued progress reporting is used, the demo waits for pending progress callbacks to finish.
6. The console application displays the results or handles the cancellation exception.

Discovery and processing are awaited sequentially rather than executed in parallel.

The two asynchronous entry points use `Task.Run()` to offload existing synchronous work to the .NET ThreadPool.

## Challenge 046 – Scan Progress Reporting

### Progress Model

The `ScanProgress` model contains:

| Property | Description |
|---|---|
| `Stage` | Current scanning stage |
| `TotalFiles` | Total number of files selected for processing |
| `ProcessedFiles` | Number of files whose processing has finished |
| `CurrentFilePath` | File associated with the current notification, where applicable |
| `PercentageComplete` | Calculated file processing percentage |

Percentage calculations use floating-point division to preserve fractional values and prevent division by zero when no files have been discovered.

The completed stage always reports 100%, including when an empty library has been scanned successfully.

### Scanning Stages

| Stage | Responsibility |
|---|---|
| `Discovering` | Discover supported media files |
| `Reconciling` | Reconcile discovered files with stored tracks |
| `Processing` | Process individual files through the incremental scanner |
| `Synchronizing` | Synchronize karaoke companion relationships |
| `Completed` | Indicate that the scanning workflow has finished successfully |

The synchronization stage is only reported for karaoke scans.

Unchanged files and files that encounter handled failures still contribute towards the processing percentage.

Files interrupted by cancellation are not counted as processed.

A processing percentage of 100% does not necessarily mean the entire scanning workflow has completed, as additional orchestration operations may still be required.

### Progress Reporting Architecture

The same optional `IProgress<ScanProgress>` instance is forwarded through the scanning services:

```text
AsyncLibraryScanService
    |
    v
LibraryScanOrchestrationService
    |
    v
IncrementalScanService
```

Each service reports progress for its own responsibilities without depending on a console application or graphical interface.

Existing callers can omit the progress reporter and continue using the scanning services without receiving progress notifications.

### Ordered Progress Callbacks

The demo uses the standard `Progress<ScanProgress>` implementation to display progress notifications during normal scanning scenarios.

In a console application without a synchronization context, progress callbacks may execute asynchronously on ThreadPool threads and are not guaranteed to complete in reporting order.

The demo introduces `SequentialProgressSynchronizationContext`, which uses a channel-based FIFO queue and a single consumer to execute progress callbacks sequentially.

When no synchronous progress handler is supplied, the `ScanWithProgressAsync()` helper:

1. Creates the dedicated synchronization context.
2. Creates a `Progress<ScanProgress>` instance that captures the context.
3. Restores the original synchronization context.
4. Starts processing queued progress callbacks.
5. Executes the asynchronous scanning workflow.
6. Completes the callback queue and awaits any remaining callbacks.

The callback queue is completed and awaited even when scanning fails or is cancelled.

This ensures that progress notifications are displayed in order and that pending notifications finish before scan statistics are displayed.

The synchronization context is isolated within the demonstration project and is not required by the production scanning services.

## Challenge 047 – Cancellation Support

### Cooperative Cancellation

The scanning services accept an optional `CancellationToken`.

Existing callers can omit the token and continue using the scanning workflow without requesting cancellation.

The demo creates a `CancellationTokenSource` and forwards its token through `ScanWithProgressAsync()`.

Cancellation is cooperative rather than forcibly interrupting a running operation.

The scanning services observe cancellation requests at explicit cancellation checkpoints using `ThrowIfCancellationRequested()`.

### Cancellation Token Propagation

The same cancellation token is forwarded throughout the scanning workflow:

```text
CancellationTokenSource
    |
    v
AsyncLibraryScanService
    |
    +--> LibraryScannerService
    |
    v
LibraryScanOrchestrationService
    |
    +--> Library reconciliation
    |
    +--> IncrementalScanService
    |
    +--> CDG relationship synchronization
```

Cancellation checkpoints allow the workflow to stop at appropriate boundaries during discovery, reconciliation, metadata extraction, incremental processing and karaoke relationship synchronization.

The asynchronous entry points also forward the cancellation token to `Task.Run()`.

### Synchronous Progress Reporting

Standard `Progress<ScanProgress>` callbacks may be queued for asynchronous execution.

Although the dedicated synchronization context preserves callback order, it does not guarantee that a callback executes before the scanner begins processing the next file.

Challenge 047 introduces `SynchronousScanProgress`, a demonstration-specific implementation of `IProgress<ScanProgress>`.

Its `Report()` method invokes the supplied callback directly on the calling thread.

The `ScanWithProgressAsync()` helper accepts an optional synchronous progress handler.

When supplied, the helper uses `SynchronousScanProgress` instead of creating the queued progress reporting infrastructure.

This makes the cancellation demonstration reproducible without artificial delays or timing-dependent cancellation requests.

Synchronous progress reporting does not make the overall asynchronous scanning workflow synchronous.

### Deterministic Cancellation

The cancellation progress callback checks that:

- The current stage is `ScanStage.Processing`.
- The current file path is not null.
- The current file belongs to the newly introduced MP3 files.
- The corresponding track has been persisted in the SQLite database.

Once these conditions are satisfied, the callback requests cancellation through `CancellationTokenSource.Cancel()`.

The production scanning services observe the cancellation request at their next cancellation checkpoint.

This approach avoids relying on filesystem enumeration order or cancelling after an arbitrary number of processed files.

### Cancellation and Database Consistency

Cancellation does not roll back previously committed database operations.

Completed reconciliation changes, successfully persisted tracks and completed karaoke companion relationship updates are retained.

Cancellation checkpoints prevent outstanding operations from continuing where possible.

An active synchronous persistence operation is allowed to finish rather than being forcibly interrupted by cancellation.

Files interrupted before persistence are not counted as processed.

The cancelled operation throws an `OperationCanceledException` instead of returning a partial scan summary.

The demo retrieves the persisted database records directly to display the state following cancellation.

### Completion Boundary

The scanning workflow checks for cancellation before reporting `ScanStage.Completed`.

Once the final cancellation checkpoint has been passed, a late cancellation request does not change a successfully completed scan into a cancelled operation.

Cancelled scans do not report the completed stage.

### Restarting a Cancelled Scan

A cancelled token source is not reused for the restarted scan.

The demo creates a fresh `CancellationTokenSource` and invokes the same asynchronous scanning workflow against the existing library and SQLite database.

Stored filesystem fingerprints allow previously completed files to be skipped.

Outstanding files are processed normally.

Recovery uses the existing incremental scanning behaviour rather than storing a separate scan checkpoint or resuming a suspended task.

## Testing and Validation

Challenge 045 introduces automated tests covering asynchronous file discovery, library orchestration, track persistence and missing-directory protection.

Challenge 046 introduces 25 additional tests covering progress reporting.

| Test Group | Tests |
|---|---:|
| ScanProgress model | 10 |
| Incremental scan progress | 5 |
| Orchestration progress | 5 |
| Async library scanner progress | 5 |
| Total | 25 |

Challenge 047 introduces 40 additional tests covering cooperative cancellation.

| Test Group | Tests |
|---|---:|
| Library scanner cancellation | 4 |
| Individual file cancellation | 5 |
| Batch processing cancellation | 6 |
| Cancellation and progress reporting | 6 |
| Reconciliation and database consistency | 6 |
| CDG relationship synchronization | 6 |
| End-to-end asynchronous cancellation | 7 |
| Total | 40 |

The progress tests use synchronous recording implementations to capture notifications reliably without depending on asynchronous callback timing.

Cancellation tests use deterministic cancellation triggers, simulated metadata readers and temporary SQLite databases to verify cancellation propagation, database consistency and recovery.

Solution validation completed successfully with:

- 493 tests passed
- 0 tests failed
- 0 tests skipped
- Successful .NET 10 solution build

All five demonstration scenarios were also executed successfully.

To run the complete test suite:

```powershell
dotnet test
```

## Limitations

- **ThreadPool offloading:** The asynchronous entry points use `Task.Run()` around existing synchronous operations. They do not provide native asynchronous filesystem or SQLite I/O.
- **Concurrent scans:** The scanning and persistence services do not guarantee safe concurrent execution using shared service instances.
- **Incomplete discovery:** Checking that a directory exists before scanning does not guarantee it remains accessible throughout discovery.
- **Simulated media:** Placeholder MP3 files and a simulated metadata reader are used instead of real media metadata.
- **Discovery progress:** Filesystem discovery reports its current stage without individual file discovery percentages.
- **Callback queue:** The demo uses an unbounded callback queue without progress throttling or backpressure.
- **Cooperative cancellation:** Cancellation is observed at explicit checkpoints and does not forcibly interrupt active synchronous filesystem, metadata extraction or database operations.
- **Partial scan results:** Cancelled scans throw an exception rather than returning a partial reconciliation result or scan summary.
- **Cancellation recovery:** Restarting performs a new discovery and reconciliation pass rather than resuming a suspended scan.
- **Synchronous progress callbacks:** The deterministic cancellation handler executes on the calling thread and does not marshal callbacks onto a graphical interface thread.
- **Demonstration-specific cancellation:** Cancellation is triggered programmatically rather than through interactive user input.
- **No graphical interface:** The workflow is demonstrated through a console application.

## Outcome

Challenge 045 establishes an asynchronous entry point for media library discovery, incremental processing and SQLite persistence.

Challenge 046 extends this architecture with optional, strongly typed progress reporting throughout the scanning workflow.

Challenge 047 introduces cooperative cancellation, preserves completed database changes and demonstrates recovery through incremental scanning.

The demonstration verifies that existing library behaviour is preserved across initial scanning, unchanged-file detection, missing-track reconciliation, cancellation and subsequent recovery.

This provides a foundation for integrating responsive, cancellable library scanning and progress indicators into a future Windows desktop application.