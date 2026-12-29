# Performance Profiling Demo

Challenge 051 – Performance Profiling

## Overview

This demo explores performance profiling techniques using the existing library scanning, incremental scanning and SQLite persistence components.

The application measures execution time and managed memory allocations across different library sizes, helping identify potential bottlenecks and evaluate scalability.

The experiments use simulated MP3 files, a temporary SQLite database and a simulated metadata reader. No existing music library is modified.

## Running the Demo

From the repository root:

```powershell
dotnet run --project KaraokeCodingChallenges.PerformanceProfiling.Demo -c Release
```

The demo generates a temporary music library, initialises SQLite, executes the profiling scenarios, validates the results and removes temporary resources afterwards.

The number of simulated tracks is controlled by the `fileCount` constant in `Program.cs`. The default dataset contains 500 tracks.

## Profiling Scenarios

The application performs the following experiments:

1. **File discovery:** Measures how long `LibraryScannerService.ScanAsync()` takes to discover supported files.
2. **Initial library scan:** Measures scanning and persistence when no tracks have previously been stored.
3. **Unchanged library scan:** Measures incremental scanning when all existing files remain unchanged.
4. **SQLite repository lookups:** Measures individual and repeated calls to `MediaTrackRepository.GetByFilePath()`.
5. **Reusable SQLite queries:** Measures ID-only SQL queries using a single open connection and reusable command.
6. **SQLite index inspection:** Examines indexes associated with the `Tracks` table.
7. **Query execution plan:** Uses `EXPLAIN QUERY PLAN` to investigate how SQLite locates tracks.
8. **Managed memory allocations:** Compares allocations from complete repository lookups and ID-only SQL queries.

## Measurement Methodology

Execution time is measured using `Stopwatch`, while managed memory allocations are measured using `GC.GetAllocatedBytesForCurrentThread()`.

The experiments follow these principles:

- Run in Release configuration.
- Generate test files and initialise the database outside measured sections.
- Warm up repeated operations before collecting measurements.
- Repeat file discovery ten times.
- Repeat SQLite lookup, query and allocation batches five times.
- Validate operation results outside measured sections where practical.
- Enable SQLite connection pooling for the main profiling scenarios.
- Dispose SQLite resources and clear connection pools before removing the temporary database.

Initial and unchanged library scans are measured once per demo execution.

`GC.GetAllocatedBytesForCurrentThread()` measures managed allocations on the executing thread. It does not measure retained memory, peak memory usage or allocations performed on other threads.

These experiments provide practical diagnostic measurements rather than statistically controlled benchmarks.

## Scalability Results

Performance was investigated using four dataset sizes: 500, 2,500, 10,000 and 25,000 simulated MP3 files.

The results below represent individual demo executions and should not be interpreted as guaranteed performance figures.

### File Discovery and Library Scanning

| Files | Discovery average | Initial scan | Unchanged scan |
| ---: | ---: | ---: | ---: |
| 500 | 1.383 ms | 6.554 s | 0.392 s |
| 2,500 | 3.730 ms | 33.117 s | 2.033 s |
| 10,000 | 26.660 ms | 151.477 s | 8.261 s |
| 25,000 | 28.778 ms | 339.470 s | 20.030 s |

File discovery measurements represent the average of ten executions. Scan measurements represent one execution per scenario.

For every dataset size, the initial scan successfully added all tracks without failures.

The unchanged scan skipped all previously persisted tracks without additional metadata reads.

At 25,000 files, the initial scan completed in approximately 5 minutes 39 seconds, while the unchanged scan completed in approximately 20 seconds.

Execution times increased broadly in proportion to dataset size, although individual measurements were affected by runtime and system conditions.

### SQLite Lookup Performance

| Files/lookups | Repository batch average | ID-only query average |
| ---: | ---: | ---: |
| 500 | 192.672 ms | 169.104 ms |
| 2,500 | 942.680 ms | 859.930 ms |
| 10,000 | 4,041.455 ms | 3,620.840 ms |
| 25,000 | 10,896.086 ms | 9,702.513 ms |

Each value represents the average of five complete lookup batches.

Repository lookups use `MediaTrackRepository.GetByFilePath()` and return complete track records. The ID-only queries reuse a single SQLite connection and command and return only the track identifier.

These approaches perform different amounts of work, so their results are not directly equivalent benchmarks.

#### Connection Pooling

An earlier 500-track experiment compared SQLite repository lookups with connection pooling enabled and disabled.

| Configuration | Average duration for 500 lookups |
| --- | ---: |
| Pooling disabled | 647.267 ms |
| Pooling enabled | 165.819 ms |

Connection pooling reduced the measured batch duration by approximately 74%.

The results were collected in separate executions, so the comparison is indicative rather than a controlled paired benchmark.

No production connection-management changes were introduced.

#### Timing Variability

During the 25,000-track repository lookup experiment, four batches completed in approximately 9.16–9.18 seconds, while the fifth took 17.80 seconds.

This outlier increased the overall average to 10.90 seconds.

The cause was not established. Possible influences include garbage collection, operating-system scheduling, background disk activity and other resource contention.

All recorded results were retained rather than excluding the slower execution.

## SQLite Index Investigation

The `Tracks` table defines `FilePath` with a unique constraint, which causes SQLite to create an automatic unique index.

Inspecting the database using `PRAGMA index_list('Tracks')` identified:

- `IX_Tracks_SourceId` – explicitly created, non-unique index.
- `sqlite_autoindex_Tracks_1` – automatically created unique index.

The execution plan for a repository-style file-path lookup returned:

```text
SEARCH Tracks USING INDEX sqlite_autoindex_Tracks_1 (FilePath=?)
```

This confirms that SQLite uses the existing file-path index rather than performing a full-table scan for the measured query.

An additional index on `FilePath` is not justified by the current findings.

## Managed Memory Allocation Results

Allocations were measured for repeated repository lookups and ID-only SQL queries.

| Files/lookups | Repository allocations | ID-only allocations |
| ---: | ---: | ---: |
| 500 | 944,056 bytes | 260,056 bytes |
| 2,500 | 4,720,056 bytes | 1,300,056 bytes |
| 10,000 | 18,880,776 bytes | 5,200,056 bytes |
| 25,000 | 47,323,323 bytes | 13,001,010 bytes |

These values represent the average managed allocations from five batches at each dataset size.

### Allocation per Operation

| Files/lookups | Repository allocation per lookup | ID-only allocation per query |
| ---: | ---: | ---: |
| 500 | 1,888 bytes | 520 bytes |
| 2,500 | 1,888 bytes | 520 bytes |
| 10,000 | 1,888 bytes | 520 bytes |
| 25,000 | 1,893 bytes | 520 bytes |

Managed allocations increased approximately in proportion to the number of operations, while allocations per operation remained relatively stable.

The ID-only queries allocated approximately 72.5% fewer managed bytes than the complete repository lookups.

This difference reflects multiple factors, including connection and command management, returned data and record materialisation. It does not establish the allocation cost of any individual factor.

The two operations are not functionally interchangeable because incremental scanning requires stored track information beyond the identifier.

## Key Findings

1. **File discovery is relatively inexpensive:** File discovery accounts for a small proportion of the total initial library scan time in the measured scenarios.
2. **Incremental scanning provides substantial benefits:** Unchanged scans avoid unnecessary metadata extraction and complete significantly faster than initial scans.
3. **Scanning scales broadly proportionally:** Execution times increased approximately with dataset size across the four measured scenarios.
4. **SQLite lookups contribute meaningful overhead:** Repeated repository operations remain a potential area for future investigation.
5. **Connection pooling improves performance:** Reusing pooled SQLite connections substantially reduced repeated lookup times in the controlled configuration comparison.
6. **Existing indexes are effective:** SQLite uses the automatically generated unique file-path index.
7. **Managed allocation costs are relatively stable:** Allocation per lookup remained approximately constant as the dataset increased.
8. **Repeated measurements are important:** Timing variability, including a significant outlier at 25,000 tracks, demonstrates the limitations of relying on averages alone.

No production performance optimisations were implemented as part of Challenge 051.

## Limitations

- The generated MP3 files contain placeholder text rather than actual audio.
- Metadata extraction uses a simulated reader.
- The experiments do not measure real media decoding or playback performance.
- Initial and unchanged scans were not repeated multiple times for each dataset size.
- Measurements depend on filesystem caching, hardware, operating-system activity and runtime behaviour.
- SQLite repository and ID-only query comparisons involve different workloads.
- Managed allocation measurements do not represent retained or peak application memory.
- The results do not establish performance characteristics for much larger libraries or concurrent workloads.

## Future Investigation

Potential follow-up investigations include:

- Profiling with real MP3 and karaoke files.
- Measuring individual orchestration and persistence stages.
- Evaluating batch retrieval of stored fingerprints.
- Investigating SQLite connection management in production workflows.
- Measuring performance with multiple library sources.
- Using BenchmarkDotNet for controlled microbenchmarks.
- Evaluating performance with larger datasets and alternative storage configurations.

Any future optimisation should be justified through measurement and supported by appropriate regression tests.
