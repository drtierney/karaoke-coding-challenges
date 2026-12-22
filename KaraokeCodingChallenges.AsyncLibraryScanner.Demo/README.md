# Challenges 045–050 – Async Library Scanner Demo

## Overview

Challenge 045 introduces asynchronous library scanning by combining file discovery with the existing incremental scanning, reconciliation and SQLite persistence workflow.

The demonstration uses `AsyncLibraryScanService` to coordinate asynchronous operations with `async`/`await`, allowing synchronous scanning work to be offloaded through `Task.Run()`.

Challenge 046 extends this workflow with strongly typed progress reporting using `IProgress<ScanProgress>` and `Progress<ScanProgress>`.

Challenge 047 introduces cooperative cancellation using `CancellationToken` and `CancellationTokenSource`, allowing library scans to stop safely while preserving previously committed database changes.

Challenge 048 introduces application lifecycle events using delegates and `EventHandler<T>`, allowing independent subscribers to receive notifications when library scans start, complete, are cancelled or fail.

Challenge 049 introduces service interfaces for library discovery and scan orchestration, demonstrating interface-based service composition while preserving the existing asynchronous scanning workflow.

Challenge 050 introduces dependency injection using `Microsoft.Extensions.DependencyInjection`. The demonstration registers scanning services and repositories through a central `ServiceConfiguration` extension method, resolves dependencies from a service scope and validates scoped and transient service lifetimes.

A ninth demonstration scenario verifies that the DI-managed scanning workflow persists an MP3 karaoke track and its associated CDG companion.

The demo builds upon the persistent library functionality introduced in Challenge 044 without replacing the existing synchronous implementations.

## Features Demonstrated

- **Asynchronous file discovery:** Discover supported media files through `ILibraryScannerService.ScanAsync()`.
- **Asynchronous orchestration:** Process discovered files through `ILibraryScanOrchestrationService.ProcessLibraryAsync()`.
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
- **Application lifecycle events:** Publish strongly typed notifications for scan initiation, completion, cancellation and failure.
- **Event subscriptions:** Register independent event handlers using named methods and lambda expressions.
- **Subscription lifetime management:** Use `IDisposable` to remove event subscriptions when a subscriber is no longer required.
- **Multiple subscribers:** Allow multiple independent handlers to receive notifications from the same event publisher.
- **Event unsubscription:** Remove individual event handlers without affecting other subscribers.
- **Subscriber exception isolation:** Handle synchronous subscriber exceptions independently without changing the underlying scan outcome.
- **Interface-based dependencies:** Coordinate scanning through service contracts rather than concrete implementations.
- **Interface-based manual composition (Challenge 049):** Demonstrate the original constructor-based composition approach before introducing the DI container.
- **Dependency injection:** Resolve scanning services and repositories through the .NET dependency injection container.
- **Composition root:** Centralise service registration through `ServiceConfiguration.AddLibraryScanningServices()`.
- **Service lifetimes:** Demonstrate scoped orchestration services and transient processing services.
- **Scope validation:** Prevent scoped scanning services from being resolved directly from the root service provider.
- **Karaoke persistence:** Verify MP3/CDG track and companion persistence through the DI-managed scanning workflow.

## Demo Library

The application creates a temporary music library and SQLite database. A separate karaoke library is introduced during the ninth scenario.

```text
karaoke-async-demo-<unique-id>/
├── library.db
├── Music/
│   ├── Queen.mp3
│   └── Muse.mp3
└── Karaoke/
    ├── Queen - Bohemian Rhapsody.mp3
    └── Queen - Bohemian Rhapsody.cdg
```

The MP3 files contain placeholder text rather than real audio data.

`AsyncDemoMetadataReader` supplies predictable metadata derived from filenames and counts metadata extraction requests.

During the cancellation demonstration, three additional simulated MP3 files are introduced:

- `Oasis.mp3`
- `Blur.mp3`
- `Coldplay.mp3`

A second library source is registered against a deliberately missing directory during the failure demonstration. This allows directory validation and failure notifications to be demonstrated without modifying the original music library.

During Challenge 050, the demonstration also creates a separate karaoke library containing matching MP3 and CDG files.

Both files contain simulated content. The asynchronous scanning workflow uses the existing karaoke pairing and SQLite persistence services to associate the CDG companion with its MP3 track.

The demonstration queries the persisted records to verify that the track and companion are associated correctly.

The temporary directory is removed when the demonstration finishes.

## Demo Scenarios

The demonstration performs nine asynchronous scanning passes.

| Pass | Scenario | Expected Behaviour |
|---|---|---|
| 1 | Initial library scan | Discover and persist two new MP3 tracks |
| 2 | Repeat scan | Skip both unchanged tracks without additional metadata extraction |
| 3 | Missing track | Mark Muse unavailable while preserving its SQLite record |
| 4 | Cancelled scan | Cancel after persisting one new track while preserving completed database changes |
| 5 | Restarted scan | Process outstanding files and skip previously completed tracks |
| 6 | Missing directory | Raise a failure event and propagate the expected exception |
| 7 | Multiple subscribers | Notify both registered completion event handlers |
| 8 | Event unsubscription | Notify the original subscriber after removing the additional handler |
| 9 | Karaoke persistence | Discover and persist an MP3 karaoke track and its matching CDG companion through dependency injection |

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

### Pass 6 – Missing Directory

The demo registers a second library source against a directory that does not exist.

The asynchronous scanning service raises `ScanStarted` before validating the directory.

Directory validation fails, causing the service to raise `ScanFailed` with the original `DirectoryNotFoundException`.

The console application catches the expected exception and continues executing the demonstration.

**Expected result:** A started notification followed by a failed notification, with no additional metadata extraction or changes to existing track records.

### Pass 7 – Multiple Subscribers

The demo registers an additional lambda-based handler against the `ScanCompleted` event while retaining the original `ScanEventSubscriber`.

The original music library is scanned again without modifying any files.

Both completion event handlers receive notifications in subscription order.

**Expected result:** Four skipped tracks, no additional metadata reads and two completion handler invocations.

### Pass 8 – Event Unsubscription

The additional completion event handler is removed using the `-=` operator.

The original music library is scanned again.

The original `ScanEventSubscriber` remains registered and continues receiving lifecycle notifications.

**Expected result:** Four skipped tracks, no additional metadata reads and only the original completion handler invoked.

### Pass 9 – Karaoke Persistence

The demo creates a separate karaoke library containing two simulated files with matching basenames:

- `Queen - Bohemian Rhapsody.mp3`
- `Queen - Bohemian Rhapsody.cdg`

A new `LibrarySourceRecord` is created with `LibrarySourceType.Karaoke`.

The DI-managed `AsyncLibraryScanService` scans this directory with `isKaraoke: true`.

The scanning workflow discovers the MP3 track, extracts its simulated metadata and persists the track using the existing incremental scanning and persistence services.

The karaoke synchronization stage associates the matching CDG companion with the persisted MP3 track.

After scanning, the demo queries `MediaTrackRepository` and `IKaraokeFileRepository` to verify that:

- The MP3 track exists in SQLite.
- The track is identified as karaoke.
- The track belongs to the correct library source.
- The CDG companion association exists.
- The persisted CDG path matches the expected file.

**Expected result:** One added track, zero failed files, zero missing tracks and all five persistence verification checks returning `True`.

This demonstrates that dependency injection preserves the existing karaoke persistence workflow, including the karaoke-capable `IncrementalScanService` construction.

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

\\* The cancelled scan does not return a reconciliation result or scan summary. These values represent expected work completed before cancellation.

### Application Event Results

| Pass | Started | Completed | Cancelled | Failed | Additional Subscriber |
|---|---:|---:|---:|---:|---:|
| 1 – Initial scan | 1 | 1 | 0 | 0 | 0 |
| 2 – Unchanged files | 1 | 1 | 0 | 0 | 0 |
| 3 – Missing track | 1 | 1 | 0 | 0 | 0 |
| 4 – Cancellation | 1 | 0 | 1 | 0 | 0 |
| 5 – Restart | 1 | 1 | 0 | 0 | 0 |
| 6 – Missing directory | 1 | 0 | 0 | 1 | 0 |
| 7 – Multiple subscribers | 1 | 1 | 0 | 0 | 1 |
| 8 – Event unsubscription | 1 | 1 | 0 | 0 | 0 |
| 9 – Karaoke persistence | 1 | 1 | 0 | 0 | 0 |
| Total | 9 | 7 | 1 | 1 | 1 |

The event columns represent notifications received by the original subscriber. The additional subscriber column represents invocations of the separately registered completion event handler.

The sixth, seventh and eighth scans do not require additional metadata extraction. The original library retains five stored tracks, of which four are available.

The following progress, cancellation and recovery examples focus on the scanning workflow. Application lifecycle event notifications introduced in Challenge 048 are illustrated separately below.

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

### Example Application Event Output

The following examples use shortened library paths and omit intermediate progress notifications for readability.

#### Successful Scan

```text
Scan started: ...\Music | Source ID: 1 | Karaoke: False
Scan completed: ...\Music | Source ID: 1 | Total: 2, Added: 2, Updated: 0, Skipped: 0, Failed: 0
```

#### Cancelled Scan

```text
Scan started: ...\Music | Source ID: 1 | Karaoke: False
Scan cancelled: ...\Music | Source ID: 1
Library scan cancelled.
Completed database changes have been retained.
```

#### Failed Scan

```text
Scan started: ...\MissingLibrary | Source ID: 2 | Karaoke: False
Scan failed: ...\MissingLibrary | Source ID: 2 | Error: Library directory not found: ...\MissingLibrary
Expected directory-not-found exception received.
```

#### Multiple Subscribers

```text
Scan started: ...\Music | Source ID: 1 | Karaoke: False
Scan completed: ...\Music | Source ID: 1 | Total: 4, Added: 0, Updated: 0, Skipped: 4, Failed: 0
Additional subscriber: Received completion notification for source 1.
```

#### Event Unsubscription

```text
Scan started: ...\Music | Source ID: 1 | Karaoke: False
Scan completed: ...\Music | Source ID: 1 | Total: 4, Added: 0, Updated: 0, Skipped: 4, Failed: 0
```

The additional completion notification is absent after the handler has been unsubscribed.

Application events execute synchronously, whereas standard progress callbacks may be queued for asynchronous execution. Progress notifications may therefore appear before, after or between application event notifications.

### Final Music Library State

| Track | Availability |
|---|---|
| Queen.mp3 | Available |
| Muse.mp3 | Unavailable |
| Blur.mp3 | Available |
| Coldplay.mp3 | Available |
| Oasis.mp3 | Available |

This confirms that cancellation does not remove previously committed records and that restarting a scan processes outstanding files without repeating completed metadata extraction.

The ninth scan independently adds a karaoke MP3 track and its associated CDG companion under a separate library source.

## Asynchronous Workflow

The demo uses the following sequence:

1\. `AsyncLibraryScanService.ScanLibraryAsync()` raises the `ScanStarted` event.

2\. The coordinator checks cancellation, validates the library directory and reports the discovery stage.

3\. `ILibraryScannerService.ScanAsync()` discovers supported files.

4\. `ILibraryScanOrchestrationService.ProcessLibraryAsync()` performs reconciliation, incremental scanning and persistence while forwarding the progress reporter and cancellation token.

5\. The coordinator raises `ScanCompleted` and returns the reconciliation result and scan summary if the workflow completes successfully.

6\. If the workflow is cancelled or fails, the coordinator raises `ScanCancelled` or `ScanFailed` as appropriate and rethrows the original exception.

7\. When queued progress reporting is used, the demo waits for pending progress callbacks to finish.

8\. The console application displays the results or handles the expected exception.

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

1\. Creates the dedicated synchronization context.

2\. Creates a `Progress<ScanProgress>` instance that captures the context.

3\. Restores the original synchronization context.

4\. Starts processing queued progress callbacks.

5\. Executes the asynchronous scanning workflow.

6\. Completes the callback queue and awaits any remaining callbacks.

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

## Challenge 048 – Application Events & Delegates

### Application Lifecycle Events

The `AsyncLibraryScanService` exposes four strongly typed application events using `EventHandler<T>`.

| Event | Event Arguments | Responsibility |
|---|---|---|
| `ScanStarted` | `ScanStartedEventArgs` | Notify subscribers of an attempted scan |
| `ScanCompleted` | `ScanCompletedEventArgs` | Notify subscribers of successful scan completion |
| `ScanCancelled` | `ScanCancelledEventArgs` | Notify subscribers of cooperative cancellation |
| `ScanFailed` | `ScanFailedEventArgs` | Notify subscribers of an unexpected scan failure |

Each event includes the library folder path and source ID.

The started event also includes the karaoke scanning flag, the completed event includes the reconciliation result and scan summary, and the failed event includes the original exception.

Events are optional, and callers can continue using the scanning service without registering any subscribers.

### Event Lifecycle

The started event is raised before the initial cancellation checkpoint and directory validation.

This ensures that attempted scans using an already-cancelled token or an unavailable directory still produce lifecycle notifications.

Under normal diagnostic operation, each attempted scan produces a started event followed by the appropriate terminal event.

```text
ScanStarted
    |
    +--> ScanCompleted
    |
    +--> ScanCancelled
    |
    +--> ScanFailed
```

Cancellation and unexpected scanning exceptions continue to propagate to the caller.

Cancelled scans do not return partial results.

A successfully completed scanning workflow may still contain handled individual file failures within its scan summary.

### Event Subscriber

The demo introduces `ScanEventSubscriber`, which subscribes to all four lifecycle events and displays their associated information in the console.

The subscriber retains a reference to the publishing service and registers its event handlers using the `+=` operator.

```csharp
using ScanEventSubscriber subscriber = new(asyncLibraryScanService);
```

The subscriber implements `IDisposable` and removes its event subscriptions using the `-=` operator when disposed.

The `using` declaration ensures subscriptions are removed automatically when execution leaves the enclosing scope.

This helps prevent long-lived publishers from retaining references to subscribers that are no longer required.

Console output remains isolated within the demonstration project rather than introducing presentation dependencies into the production scanning services.

### Multiple Subscribers and Unsubscription

Multiple independent event handlers can subscribe to the same application event.

The demo registers an additional completion handler using a lambda expression.

```csharp
EventHandler<ScanCompletedEventArgs> additionalHandler =
    (_, e) => Console.WriteLine(
        $"Additional subscriber: Received completion notification for source {e.SourceId}.");
asyncLibraryScanService.ScanCompleted += additionalHandler;
```

Both registered completion handlers receive notifications in subscription order.

The additional handler is subsequently removed using the same delegate reference.

```csharp
asyncLibraryScanService.ScanCompleted -= additionalHandler;
```

Removing the additional handler does not affect the original subscriber or the scanning service.

### Subscriber Exception Isolation

Standard multicast delegate invocation stops when an event handler throws an unhandled exception.

The scanning service introduces a generic `RaiseEvent<TEventArgs>()` method that retrieves individual subscribers using `GetInvocationList()`.

Each synchronous event handler is invoked within its own exception-handling boundary.

Subscriber exceptions are reported using `System.Diagnostics.Trace.TraceError()`.

Assuming diagnostic reporting succeeds, this allows subsequent subscribers to receive their notifications without changing the underlying scan outcome.

Subscriber failures do not incorrectly classify completed scans as failed or replace the original cancellation or scanning exception.

### Events and Progress Reporting

Application lifecycle events complement the existing progress reporting and cancellation mechanisms rather than replacing them.

| Mechanism | Responsibility |
|---|---|
| `IProgress<ScanProgress>` | Report operation-specific scanning progress |
| `EventHandler<T>` | Notify interested subscribers of lifecycle changes |
| `CancellationToken` | Allow callers to request cooperative cancellation |

Application event handlers execute synchronously on the thread raising the event.

Standard `Progress<ScanProgress>` callbacks may be queued for asynchronous execution.

Although the demonstration preserves the ordering of progress callbacks, it does not guarantee ordering between progress callbacks and application events.

For example, a `ScanCompleted` notification may be displayed before the final queued progress notification.

The underlying scan has completed successfully, but pending progress callbacks have not yet finished executing.

The demo continues to drain pending progress callbacks before displaying the returned scan statistics.

## Challenge 049 – Service Interfaces

Challenge 049 updates the demonstration to consume explicit service contracts for library discovery and orchestration.

### Interface-Based Service Composition

During Challenge 049, the demonstration manually constructed concrete service implementations while declaring dependencies through the corresponding interfaces.

The following code illustrates the original approach before Challenge 050 introduced dependency injection.

```csharp
ILibraryScannerService libraryScannerService = new LibraryScannerService();
ILibraryScanOrchestrationService orchestrationService = new LibraryScanOrchestrationService(
    trackRepository,
    fingerprintProvider,
    reconciliationService,
    reconciliationPersistenceService,
    incrementalScanService,
    karaokeFileRepository);
AsyncLibraryScanService asyncLibraryScanService = new(
    libraryScannerService,
    orchestrationService);
```

`AsyncLibraryScanService` receives both dependencies through its constructor without depending directly on their concrete types.

At this stage, the calling application was responsible for constructing and connecting the service implementations. Challenge 050 replaces this manual wiring in the demo with container-based service resolution.

### Behaviour Preservation

No additional scanning scenarios are required for Challenge 049.

The existing eight demonstration scenarios verify that the introduction of service interfaces preserves:

- Asynchronous file discovery and incremental processing.
- Unchanged-file detection and missing-track reconciliation.
- Progress reporting.
- Cooperative cancellation and recovery.
- Database consistency.
- Application lifecycle events and subscriber behaviour.
- Directory validation and exception propagation.

All eight demonstration scenarios were executed successfully following the interface-based changes.

Dependency injection containers, service registration and lifetime management were outside the scope of Challenge 049; they are introduced in Challenge 050.

## Challenge 050 – Dependency Injection

Challenge 050 replaces the demo’s manual service construction with a .NET dependency injection container, retaining the interface-based contracts introduced in Challenge 049.

### Composition Root and Service Registration

`Program.cs` acts as the composition root: it creates the service collection, delegates registration to `ServiceConfiguration.AddLibraryScanningServices(connectionString)`, builds the provider, creates a scope and resolves the asynchronous scanning coordinator.

```csharp
IServiceCollection services = new ServiceCollection();
services.AddLibraryScanningServices(connectionString);
using ServiceProvider provider = services.BuildServiceProvider(validateScopes: true);
using IServiceScope scope = provider.CreateScope();
AsyncLibraryScanService asyncLibraryScanService =
    scope.ServiceProvider.GetRequiredService<AsyncLibraryScanService>();
```

The `ServiceConfiguration` extension method registers interface mappings, concrete processing services, database repositories and persistence services. Factory registrations pass the SQLite connection string to constructors that require it. The container supplies the other registered constructor dependencies.

Database schema initialisation stays explicit in `Program.cs`, because registering or resolving services does not initialise the SQLite database. Library sources are created through a DI-resolved `LibrarySourceRepository`.

### Service Lifetimes

| Lifetime | Registered services | Behaviour |
|---|---|---|
| Scoped | `AsyncLibraryScanService`, `ILibraryScanOrchestrationService` | One instance of each service per DI scope |
| Transient | Scanner, incremental scanning and processing services, repositories and persistence services | New instance whenever the container resolves the service |

The application maintains one scope across the demonstration. This allows the same scanning coordinator to retain event subscriptions during the nine scenarios. It does not imply that a scope automatically corresponds to one scan operation; the application controls scope boundaries.

The demo uses `validateScopes: true` to detect invalid attempts to resolve scoped services from the root provider. The DI scope and provider are disposed through `using` declarations.

### Karaoke Persistence Through DI

The ninth pass creates a separate karaoke source and scans a simulated MP3/CDG pair using `isKaraoke: true`. The demo retrieves the persisted media track and CDG association and checks their paths, karaoke flag and source ID.

This verifies the karaoke persistence behaviour of the DI-composed workflow, including successful construction of the karaoke-capable incremental scanning service. The checks validate successful persistence; they are not a dedicated transactional rollback test.

### Configuration Tests

The `KaraokeCodingChallenges.AsyncLibraryScanner.Tests` project contains four focused xUnit tests for the registration configuration: successful coordinator resolution; identity within a scope; distinct instances across scopes; and rejection of root-provider resolution when scope validation is enabled.

```powershell
dotnet test KaraokeCodingChallenges.AsyncLibraryScanner.Tests
```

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

Challenge 048 introduces 16 additional tests covering application events and subscriber behaviour.

| Test Group | Tests |
|---|---:|
| Lifecycle events | 5 |
| Event arguments and publisher identity | 5 |
| Subscription behaviour | 2 |
| Subscriber exception isolation | 4 |
| Total | 16 |

The event tests use temporary libraries, isolated SQLite databases and simulated metadata readers.

Tests verify lifecycle event ordering, strongly typed event arguments, multiple subscriptions, unsubscription and preservation of scan outcomes when synchronous event subscribers throw exceptions.

Challenge 049 introduces four additional unit tests covering interface-based service coordination.

| Test Group | Tests |
|---|---:|
| Successful service coordination | 1 |
| Dependency argument forwarding | 1 |
| Discovery failure handling | 1 |
| Pre-cancelled operation handling | 1 |
| Total | 4 |

The tests use controlled implementations of `ILibraryScannerService` and `ILibraryScanOrchestrationService` to verify the coordinator independently of actual file discovery and SQLite persistence.

At the completion of Challenge 049, solution validation reported:

- 513 tests passed
- 0 tests failed
- 0 tests skipped
- Successful .NET 10 solution build

All eight demonstration scenarios were executed successfully using interface-based service composition during Challenge 049.

For Challenge 050, the new DI test project passed all four tests (zero failures and zero skips). The full solution build and test run were also reported as successful, and all nine demonstration scenarios completed, including MP3/CDG persistence verification.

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
- **Event execution:** Application event handlers execute synchronously. Slow subscribers may delay completion of the scanning operation.
- **Event and progress ordering:** Application events may be displayed before pending asynchronous progress callbacks have completed.
- **Asynchronous event handlers:** Exceptions raised asynchronously by `async void` subscribers are not isolated by the generic event invocation method.
- **Diagnostic reporting:** Subscriber exceptions are reported through configured trace listeners. Exceptions thrown by diagnostic listeners are not independently isolated.
- **Mutable result objects:** Completed event arguments expose the original reconciliation result and scan summary objects rather than immutable snapshots.
- **Thread marshalling:** Application events do not automatically marshal notifications onto a graphical interface thread.
- **Library source identity:** The scanning service accepts the library folder path and source ID independently without validating their relationship.
- **No graphical interface:** The workflow is demonstrated through a console application.
- **Demonstration-specific composition:** The service registration extension method currently lives in the console demo project; it is not yet a reusable application-wide composition module.

## Outcome

Challenge 045 establishes an asynchronous entry point for media library discovery, incremental processing and SQLite persistence.

Challenge 046 extends this architecture with optional, strongly typed progress reporting throughout the scanning workflow.

Challenge 047 introduces cooperative cancellation, preserves completed database changes and demonstrates recovery through incremental scanning.

Challenge 048 introduces strongly typed application lifecycle events, multiple event subscriptions, subscription lifetime management and synchronous subscriber exception isolation.

Challenge 049 introduces explicit scanning service contracts, reduces coupling between the asynchronous coordinator and its dependencies, and demonstrates interface-based service composition without changing existing scanning behaviour.

Challenge 050 introduces container-based service registration and resolution, scoped and transient lifetimes, and focused DI configuration tests. Its ninth demonstration verifies MP3/CDG persistence using the DI-managed scanning workflow.

The demonstration verifies that existing library behaviour is preserved across initial scanning, unchanged-file detection, missing-track reconciliation, cancellation, subsequent recovery, directory validation failures and event subscription changes, and adds verification of karaoke track and companion persistence.

This provides a foundation for integrating DI-composed, responsive, cancellable and event-driven library scanning into a future Windows desktop application.
