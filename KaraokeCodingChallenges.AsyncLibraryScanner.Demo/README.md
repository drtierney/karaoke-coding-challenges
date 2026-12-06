# Challenge 045 – Async Library Scanner Demo

## Overview

Challenge 045 introduces asynchronous library scanning by combining file discovery with the existing incremental scanning, reconciliation and SQLite persistence workflow.

The demonstration uses `AsyncLibraryScanService` to coordinate asynchronous operations with `async`/`await`, allowing synchronous scanning work to be offloaded through `Task.Run()`.

The demo builds upon the persistent library functionality introduced in Challenge 044 without replacing the existing synchronous implementations.

## Features Demonstrated

- **Asynchronous file discovery:** Discover supported media files using `LibraryScannerService.ScanAsync()`.
- **Asynchronous orchestration:** Process discovered files using `LibraryScanOrchestrationService.ProcessLibraryAsync()`.
- **Async coordination:** Use `AsyncLibraryScanService.ScanLibraryAsync()` to execute discovery and processing sequentially.
- **Incremental scanning:** Skip unchanged files using stored filesystem fingerprints.
- **SQLite persistence:** Save discovered media tracks and preserve existing records across scans.
- **Library reconciliation:** Identify missing files and mark their records unavailable rather than deleting them.
- **Metadata extraction:** Use a simulated metadata reader to verify that unchanged files are not processed unnecessarily.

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

The temporary directory is removed when the demonstration finishes.

## Demo Scenarios

The demonstration performs three asynchronous scanning passes.

| Pass | Scenario | Expected Behaviour |
|---|---|---|
| 1 | Initial library scan | Discover and persist two new MP3 tracks |
| 2 | Repeat scan | Skip both unchanged tracks without additional metadata extraction |
| 3 | Missing track | Mark Muse unavailable while preserving its SQLite record |

### Pass 1 – Initial Scan

The scanner discovers `Queen.mp3` and `Muse.mp3`.

Both files are new, so the incremental scanning service extracts their metadata and persists two track records.

**Expected result:** Two added tracks, zero failures and two metadata reads.

### Pass 2 – Unchanged Files

The same library is scanned again without modifying either file.

Both filesystem fingerprints match their persisted values, so metadata extraction is skipped.

**Expected result:** Two skipped tracks and no additional metadata reads.

The SQLite database continues to contain two track records.

### Pass 3 – Missing Track

The demo deletes `Muse.mp3` and scans the library again.

The scanner discovers the remaining Queen track, while reconciliation identifies Muse as missing.

Muse's SQLite record is retained but marked unavailable using `IsAvailable = false`.

**Expected result:** One skipped track, one missing track and no additional metadata reads.

The final database contains two stored tracks, of which one is available.

## Running the Demo

From the repository root:

```powershell
dotnet run --project KaraokeCodingChallenges.AsyncLibraryScanner.Demo
```

The project targets .NET 10.

No external media files, configured music libraries or existing SQLite database are required.

## Expected Results

| Statistic | Initial Scan | Unchanged Scan | Missing Track |
|---|---:|---:|---:|
| Total | 2 | 2 | 1 |
| Added | 2 | 0 | 0 |
| Updated | 0 | 0 | 0 |
| Skipped | 0 | 2 | 1 |
| Failed | 0 | 0 | 0 |
| Missing tracks | 0 | 0 | 1 |
| Metadata reads (cumulative) | 2 | 2 | 2 |

### Final Database State

```text
Stored tracks: 2
Available tracks: 1
Muse still stored: True
Muse marked unavailable: True
```

This confirms that missing media files do not cause their existing SQLite records to be deleted.

## Asynchronous Workflow

The demo uses the following sequence:

1. `AsyncLibraryScanService.ScanLibraryAsync()` validates the library directory.
2. `LibraryScannerService.ScanAsync()` discovers supported files.
3. `LibraryScanOrchestrationService.ProcessLibraryAsync()` performs reconciliation, incremental scanning and persistence.
4. The coordinator awaits the processing result and returns the reconciliation result and scan summary.
5. The console application displays the results.

Discovery and processing are awaited sequentially rather than executed in parallel.

The two asynchronous entry points use `Task.Run()` to offload existing synchronous work to the .NET ThreadPool.

## Testing and Validation

Challenge 045 introduces automated tests covering asynchronous file discovery, library orchestration, track persistence and missing-directory protection.

Final solution validation completed successfully with:

- 428 tests passed
- 0 tests failed
- 0 tests skipped
- Successful .NET 10 solution build

To run the complete test suite:

```powershell
dotnet test
```

## Limitations

- **ThreadPool offloading:** The asynchronous entry points use `Task.Run()` around existing synchronous operations. They do not provide native asynchronous filesystem or SQLite I/O.
- **Concurrent scans:** The scanning and persistence services do not guarantee safe concurrent execution using shared service instances.
- **Incomplete discovery:** Checking that a directory exists before scanning does not guarantee it remains accessible throughout discovery.
- **Simulated media:** Placeholder MP3 files and a simulated metadata reader are used instead of real media metadata.
- **No progress reporting:** Scan progress notifications are planned for Challenge 046.
- **No cancellation support:** Cancellation tokens and user-controlled cancellation are planned for Challenge 047.
- **No graphical interface:** The workflow is demonstrated through a console application.

## Outcome

Challenge 045 establishes an asynchronous entry point for media library discovery, incremental processing and SQLite persistence.

The demonstration verifies that existing library behaviour is preserved across initial scanning, unchanged-file detection and missing-track reconciliation.

This provides a foundation for integrating library scanning into a future Windows desktop application without requiring the calling UI to perform long-running synchronous scanning work directly.