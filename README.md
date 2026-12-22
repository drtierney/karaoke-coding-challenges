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

Milestone challenges periodically bring several earlier components together into larger workflows. The longer-term goal is to use the knowledge gained from these challenges when developing a separate Windows music and karaoke application.


## Current Progress

The challenge series has completed **Challenge 050 – Dependency Injection**, the sixth challenge in the Application Architecture phase.

Challenge 050 builds on the service interfaces introduced in Challenge 049 by adding dependency injection using `Microsoft.Extensions.DependencyInjection`.

The asynchronous library scanning demonstration now uses a central `ServiceConfiguration` extension method to register application services and repositories. These dependencies are resolved through a dependency injection container rather than manually constructed in `Program.cs`.

The implementation demonstrates:

- **Constructor injection:** Supply service dependencies through constructors using existing service interfaces.
- **Service registration:** Map interfaces to concrete implementations and configure services requiring SQLite connection strings.
- **Scoped lifetimes:** Reuse the asynchronous scanning coordinator and orchestration service within a service scope.
- **Transient lifetimes:** Create new instances of lower-level scanning, persistence and repository services as required.
- **Composition root:** Centralise dependency registration and service provider creation.
- **Scope validation:** Detect attempts to resolve scoped services directly from the root provider.

The implementation builds upon:

- **Challenge 049 – Service Interfaces**, which introduced explicit contracts and interface-based constructor injection.
- **Challenge 048 – Application Events & Delegates**, which introduced application lifecycle events and subscriber management.
- **Challenge 047 – Cancellation Support**, which introduced cooperative cancellation and recovery.
- **Challenge 046 – Scan Progress Reporting**, which introduced strongly typed progress reporting.
- **Challenge 045 – Async Library Scanner**, which introduced asynchronous file discovery and library processing.

The [Async Library Scanner demo](KaraokeCodingChallenges.AsyncLibraryScanner.Demo/README.md) now demonstrates nine scanning scenarios covering initial scanning, incremental processing, reconciliation, cancellation, recovery, error handling, application events and karaoke persistence.

The ninth scenario verifies that the DI-managed scanning workflow successfully persists an MP3 karaoke track and its associated CDG companion.

The new [Async Library Scanner Tests](KaraokeCodingChallenges.AsyncLibraryScanner.Tests/README.md) project introduces four xUnit tests covering dependency resolution, scoped service identity, isolation between scopes and root-provider scope validation.

The implementation has passed the full .NET 10 solution build and regression test suite. All nine demonstration scenarios have also been executed successfully.

The underlying architecture continues to build upon **Challenge 044 – Persistent Library Milestone**, which integrated SQLite persistence, incremental scanning, reconciliation and MP3/CDG companion-file management.

The [Persistent Library Milestone demo](KaraokeCodingChallenges.PersistentLibraryMilestone/README.md) remains available to demonstrate the earlier integrated persistent library workflow.

The next planned challenge is **Challenge 051 – Performance Profiling**, following completion and merging of Challenge 050.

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
dotnet test
```

Individual challenge READMEs contain additional information about their implementation, concepts practised, tests, and example output where applicable.

## Development Conventions

The repository follows shared development, formatting and naming
conventions across both coding challenges and technical maintenance
activities.

See [Repository Development Conventions](CONTRIBUTING.md) for guidance
on issue titles, branch names, commit messages, pull requests, code
style and formatting validation.

Repository-wide formatting and code style preferences are defined in
[.editorconfig](.editorconfig).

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
| 051 | Performance Profiling | ☐ Planned |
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
