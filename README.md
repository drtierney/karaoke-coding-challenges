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

Milestone challenges periodically bring several earlier components together into larger workflows. The longer-term goal is to use the knowledge gained from these challenges when developing a separate Windows music and karaoke application.


## Current Progress

The challenge series has completed **Challenge 048 – Application Events & Delegates**, the fourth challenge in the Application Architecture phase.

Challenge 048 introduces strongly typed application lifecycle events using delegates and `EventHandler<T>`, allowing independent application components to receive notifications when library scans start, complete, are cancelled or fail.

The `AsyncLibraryScanService` exposes four lifecycle events with dedicated event argument classes, providing subscribers with library source information, scan results and original exceptions where applicable.

A generic event invocation method isolates synchronous subscriber exceptions and reports them through diagnostic tracing. Provided diagnostic reporting succeeds, subsequent subscribers continue receiving notifications without changing the underlying scan outcome.

The implementation demonstrates multiple event subscribers, lambda-based event handlers, explicit unsubscription and subscription lifetime management using `IDisposable`.

Application lifecycle events complement the existing scanning progress reporting and cooperative cancellation mechanisms without introducing dependencies on a specific presentation framework.

The implementation builds upon:

- **Challenge 047 – Cancellation Support**, which introduced cooperative cancellation throughout the scanning workflow while preserving previously committed database changes and supporting recovery through incremental scanning.
- **Challenge 046 – Scan Progress Reporting**, which introduced strongly typed progress notifications using `IProgress<ScanProgress>` and `Progress<ScanProgress>`.
- **Challenge 045 – Async Library Scanner**, which introduced asynchronous file discovery and library processing using `Task.Run()`, `Task`, and `async`/`await`.

The [Async Library Scanner demo](KaraokeCodingChallenges.AsyncLibraryScanner.Demo/README.md) demonstrates eight scanning scenarios:

- Initial discovery and persistence of two media tracks.
- Skipping unchanged files without repeating metadata extraction.
- Missing-track reconciliation while preserving existing SQLite records.
- Cooperative cancellation after successfully persisting a new track.
- Restarting a cancelled scan and processing outstanding files without repeating completed metadata extraction.
- Missing-directory validation with failure event notification and exception propagation.
- Multiple subscribers receiving the same completion event.
- Event unsubscription without affecting remaining subscribers.

The demo uses a dedicated sequential synchronization context to display progress notifications in reporting order during normal scanning scenarios, a synchronous progress reporter to demonstrate deterministic cancellation, and an event subscriber to display application lifecycle notifications.

The underlying scanning architecture builds upon **Challenge 044 – Persistent Library Milestone**, which integrated SQLite persistence, incremental scanning, library reconciliation, and MP3+CDG companion-file management into a complete workflow.

The [Persistent Library Milestone demo](KaraokeCodingChallenges.PersistentLibraryMilestone/README.md) continues to demonstrate seven scanning scenarios, including metadata updates, karaoke companion synchronisation, missing-file reconciliation, and track restoration.

Challenge 048 introduces 16 additional automated tests covering lifecycle event ordering, strongly typed event arguments, publisher identity, multiple subscribers, unsubscription and synchronous subscriber exception isolation.

The latest full solution validation completed successfully with **509 passing tests**, no failures, and no skipped tests.

All eight asynchronous scanning demonstration scenarios were also executed successfully.

The next planned challenge is **Challenge 049 – Service Interfaces**.

The challenge table below shows the completed challenges and the currently planned roadmap. More detailed information, including concepts, dependencies, expected outcomes, and notes, is available in the [roadmap](roadmap/README.md).


## Technologies and Tools

- C#
- .NET 10
- xUnit
- System.Text.Json
- Microsoft.Data.Sqlite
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
| 049 | Service Interfaces | ☐ Planned |
| 050 | Dependency Injection | ☐ Planned |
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
