# C# Karaoke Challenges

[![.NET Build and Test](https://github.com/drtierney/karaoke-coding-challenges/actions/workflows/dotnet.yaml/badge.svg?branch=main)](https://github.com/drtierney/karaoke-coding-challenges/actions/workflows/dotnet.yaml)

A collection of C# coding challenges designed to improve my C# skills while exploring concepts that could eventually contribute towards a Windows music and karaoke application.

## About This Repository

This repository documents my progression through a series of practical C# challenges. Rather than building a complete application immediately, each challenge focuses on a particular language feature, programming concept, or application component.

The challenges build on one another over time, starting with core C# concepts and gradually introducing areas such as:

- Collections and LINQ
- File and path handling
- Metadata processing
- Configuration and validation
- Exception handling
- Asynchronous programming with `Task` and `async`/`await`
- Strongly typed progress reporting with `IProgress<T>` and `Progress<T>`
- Cooperative cancellation with `CancellationToken` and `CancellationTokenSource`
- Application events and delegates with `EventHandler<T>`
- Event subscriptions and subscriber lifetime management
- Unit and integration testing with xUnit
- JSON serialization and persistence
- Playlists and playback state
- Search, filtering, and Smart Lists
- Dependency injection and application composition
- Service interfaces and explicit contracts
- Dependency inversion and interface-based constructor injection
- Isolated service testing using test doubles
- Performance profiling using `Stopwatch`, SQLite query plans and managed allocation measurements

Milestone challenges periodically bring several earlier components together into larger workflows. The longer-term goal is to use the knowledge gained from these challenges when developing a separate Windows music and karaoke application.


## Current Progress

The challenge series has completed **Challenge 050 – Dependency Injection** and is progressing through **Challenge 051 – Performance Profiling**, the seventh challenge in the Application Architecture phase.

Challenge 051 introduces performance measurement using `Stopwatch`, SQLite query profiling, execution plan inspection and managed memory allocation analysis.

The [Performance Profiling demo](KaraokeCodingChallenges.PerformanceProfiling.Demo/README.md) uses temporary simulated MP3 files and an isolated SQLite database to investigate:

- File discovery performance.
- Initial and unchanged library scans.
- Individual and repeated SQLite repository lookups.
- The impact of SQLite connection pooling.
- Query execution using reusable database connections.
- SQLite indexes and query execution plans.
- Managed memory allocations using `GC.GetAllocatedBytesForCurrentThread()`.
- Scalability across datasets containing 500, 2,500, 10,000 and 25,000 simulated tracks.

The experiments demonstrate the performance benefits of incremental scanning and SQLite connection pooling, while confirming that existing file-path lookups use an appropriate index.

The implementation has passed its Release build, demonstration execution and full solution regression tests. No production performance optimisations were introduced.

The challenge builds upon the asynchronous scanning, incremental processing and SQLite persistence functionality developed in earlier challenges.

The [Async Library Scanner demo](KaraokeCodingChallenges.AsyncLibraryScanner.Demo/README.md) continues to demonstrate the dependency injection, cancellation, recovery, progress reporting and application events functionality completed through Challenge 050.

The next planned challenge is **Challenge 052 – Broader Unit & Integration Testing**, followed by **Challenge 053 – Application Architecture Milestone**.

The table below shows completed challenges and the remaining roadmap. Detailed requirements, dependencies and expected outcomes are documented in the [challenge roadmap](roadmap/README.md).


## Technologies and Tools

- C#
- .NET 10
- xUnit
- System.Text.Json
- Microsoft.Data.Sqlite
- Microsoft.Extensions.DependencyInjection
- TagLibSharp
- Visual Studio

## Building and Testing

Clone the repository and build the solution from the repository root:

```text
dotnet build
```

Run the complete test suite with:

```text
dotnet test KaraokeCodingChallenges.slnx
```

Individual challenge READMEs contain additional information about their implementation, concepts practised, tests, and example output where applicable.

## Development Conventions

The repository follows shared development, formatting and naming conventions across both coding challenges and technical maintenance activities.

See [Repository Development Conventions](CONTRIBUTING.md) for guidance on issue titles, branch names, commit messages, pull requests, code style and formatting validation.

Repository-wide formatting and code style preferences are defined in [.editorconfig](.editorconfig).

NuGet package versions are managed centrally through [Directory.Packages.props](Directory.Packages.props). See the [NuGet Package Management](CONTRIBUTING.md#nuget-package-management) guidelines for adding and updating dependencies.

## Architecture Documentation

The solution's project dependencies, service relationships and architectural boundaries are documented in the [Architecture Documentation](docs/architecture/README.md).

These diagrams describe the current implementation and complement the educational challenge roadmap.

## Challenges

| #   | Challenge | Status |
|-----|-----------|--------|
| 001 | [MediaTrack Model](KaraokeCodingChallenges.MediaTrack/README.md) | ☑ Completed |
| 002 | [Library Scanner](KaraokeCodingChallenges.LibraryScanner/README.md) | ☑ Completed |
| 003 | [Karaoke File Pairing](KaraokeCodingChallenges.KaraokeFilePairing/README.md) | ☑ Completed |
| 004 | [Media Type Detection](KaraokeCodingChallenges.MediaTypeDetection/README.md) | ☑ Completed |
| 005 | [File Validation](KaraokeCodingChallenges.FileValidation/README.md) | ☑ Completed |
| 006 | [Media Library](KaraokeCodingChallenges.MediaLibrary/README.md) | ☑ Completed |
| 007 | [Media Library Queries](KaraokeCodingChallenges.MediaLibraryQueries/README.md) | ☑ Completed |
| 008 | [Media Library Filtering](KaraokeCodingChallenges.MediaLibraryFiltering/README.md) | ☑ Completed |
| 009 | [Track Sorting](KaraokeCodingChallenges.TrackSorting/README.md) | ☑ Completed |
| 010 | [Duplicate Detection](KaraokeCodingChallenges.DuplicateDetection/README.md) | ☑ Completed |
| 011 | [Media Library Processor](KaraokeCodingChallenges.MediaLibraryProcessor/README.md) | ☑ Completed |
| 012 | [Media Metadata Model](KaraokeCodingChallenges.MediaMetadata/README.md) | ☑ Completed |
| 013 | [Read Embedded Audio Metadata](KaraokeCodingChallenges.MediaMetadataScanner/README.md#challenge-013---read-embedded-audio-metadata) | ☑ Completed |
| 014 | [Filename Metadata Fallback](KaraokeCodingChallenges.MediaMetadataScanner/README.md#challenge-014---filename-metadata-fallback) | ☑ Completed |
| 015 | [Metadata Resolution](KaraokeCodingChallenges.MetadataResolution/README.md) | ☑ Completed |
| 016 | [Metadata Reader Interface](KaraokeCodingChallenges.MetadataReader/README.md) | ☑ Completed |
| 017 | [Metadata Resolution Tests](KaraokeCodingChallenges.Metadata.Tests/README.md) | ☑ Completed |
| 018 | [Scan Result Model](KaraokeCodingChallenges.ScanResult/README.md) | ☑ Completed |
| 019 | [Exception Handling & Error Reporting](KaraokeCodingChallenges.MediaScanService/README.md) | ☑ Completed |
| 020 | [Scan Statistics](KaraokeCodingChallenges.ScanStatistics/README.md) | ☑ Completed |
| 021 | [Metadata Library Milestone](KaraokeCodingChallenges.MetadataLibraryMilestone/README.md) | ☑ Completed |
| 022 | [Configuration File](KaraokeCodingChallenges.Configuration/README.md#challenge-022---configuration-file) | ☑ Completed |
| 023 | [Configuration Validation](KaraokeCodingChallenges.Configuration/README.md#challenge-023---configuration-validation) | ☑ Completed |
| 024 | [Multiple Library Sources](KaraokeCodingChallenges.Configuration/README.md#challenge-024---multiple-library-sources) | ☑ Completed |
| 025 | [Source-Specific Scan Rules](KaraokeCodingChallenges.MetadataLibraryMilestone/README.md#source-specific-scan-rules) | ☑ Completed |
| 026 | [Playlist Model](KaraokeCodingChallenges.Playlist/README.md) | ☑ Completed |
| 027 | [M3U Playlist Import & Export](KaraokeCodingChallenges.PlaylistFile/README.md) | ☑ Completed |
| 028 | [Playback Queue Manager](KaraokeCodingChallenges.Playback/README.md) | ☑ Completed |
| 029 | [Playback History & Play Counts](KaraokeCodingChallenges.PlaybackHistory/README.md) | ☑ Completed |
| 030 | [Favourites](KaraokeCodingChallenges.Favourites/README.md) | ☑ Completed |
| 031 | [Smart Lists](KaraokeCodingChallenges.SmartLists/README.md) | ☑ Completed |
| 032 | [Advanced Search & Filter Rules](KaraokeCodingChallenges.SmartLists/README.md#challenge-032---advanced-search--filter-rules) | ☑ Completed |
| 033 | [Search & Playlist Milestone](KaraokeCodingChallenges.SearchPlaylistMilestone/README.md) | ☑ Completed |
| 034 | [JSON Library Persistence](KaraokeCodingChallenges.LibraryPersistence/README.md) | ☑ Completed |
| 035 | [SQLite Fundamentals](KaraokeCodingChallenges.Sqlite/README.md) | ☑ Completed |
| 036 | [Media Library Database Schema](KaraokeCodingChallenges.MediaLibraryDatabase/README.md) | ☑ Completed |
| 037 | [Database Data Access Layer](KaraokeCodingChallenges.MediaLibraryDatabase/README.md#challenge-037---database-data-access-layer) | ☑ Completed |
| 038 | [Persist Scanned Tracks](KaraokeCodingChallenges.MediaLibraryDatabase/README.md#challenge-038---persist-scanned-tracks) | ☑ Completed |
| 039 | [Database-Backed Search](KaraokeCodingChallenges.MediaLibrarySearch/README.md) | ☑ Completed |
| 040 | [Incremental Library Scanning](KaraokeCodingChallenges.IncrementalScanning/README.md) | ☑ Completed |
| 041 | [Library Reconciliation](KaraokeCodingChallenges.IncrementalScanning/README.md#challenge-041---library-reconciliation) | ☑ Completed |
| 042 | [File System Watcher Library Updates](KaraokeCodingChallenges.IncrementalScanning/README.md#challenge-042---file-system-watcher-library-updates) | ☑ Completed |
| 043 | [Database & Persistence Testing](KaraokeCodingChallenges.MediaLibraryDatabase.Tests/README.md#challenge-043---database--persistence-testing) | ☑ Completed |
| 044 | [Persistent Library Milestone](KaraokeCodingChallenges.PersistentLibraryMilestone/README.md) | ☑ Completed |
| 045 | [Async Library Scanner](KaraokeCodingChallenges.AsyncLibraryScanner.Demo/README.md) | ☑ Completed |
| 046 | [Scan Progress Reporting](KaraokeCodingChallenges.IncrementalScanning/README.md#challenge-046---scan-progress-reporting) | ☑ Completed |
| 047 | [Cancellation Support](KaraokeCodingChallenges.IncrementalScanning/README.md#challenge-047---cancellation-support) | ☑ Completed |
| 048 | [Application Events & Delegates](KaraokeCodingChallenges.IncrementalScanning/README.md#challenge-048---application-events--delegates) | ☑ Completed |
| 049 | [Service Interfaces](KaraokeCodingChallenges.IncrementalScanning/README.md#challenge-049---service-interfaces) | ☑ Completed |
| 050 | [Dependency Injection](KaraokeCodingChallenges.AsyncLibraryScanner.Demo/README.md#challenge-050--dependency-injection) | ☑ Completed |
| 051 | [Performance Profiling](KaraokeCodingChallenges.PerformanceProfiling.Demo/README.md) | ☑ Completed |
| 052 | Broader Unit & Integration Testing | ☐ Planned |
| 053 | Application Architecture Milestone | ☐ Planned |
| 054 | Playback State Model | ☐ Planned |
| 055 | Player Commands | ☐ Planned |
| 056 | Karaoke Track Model | ☐ Planned |
| 057 | Karaoke Playback Coordination | ☐ Planned |
| 058 | MVVM & ViewModels | ☐ Planned |
| 059 | Desktop Library UI | ☐ Planned |
| 060 | Now Playing & Karaoke UI | ☐ Planned |
| 061 | Mini Karaoke Player Milestone | ☐ Planned |

## License

This project is licensed under the MIT License. See [LICENSE](LICENSE) for details.
