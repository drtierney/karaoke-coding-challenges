# C# Karaoke Challenge Roadmap

This directory contains the roadmap used to plan the C# Karaoke Challenges.

The roadmap has evolved alongside the challenge series as earlier challenges have been completed and the longer-term application architecture has become clearer.

## Current Roadmap

The current roadmap is:

- [`challenge-roadmap-v1.3.json`](challenge-roadmap-v1.3.json)

Version 1.3 was introduced following completion of **Milestone 3 – Search & Playlist Milestone** and continues to track progress through subsequent challenges.

The roadmap is stored as JSON to provide a structured representation of each challenge, including:

- Challenge number and title
- Phase and category
- Key concepts
- Dependencies on earlier challenges
- Expected outcome
- Completion status
- Notes

JSON replaces CSV as the current roadmap format from version 1.3 onward. This makes structured values such as concepts and challenge dependencies easier to represent and provides a format that can be consumed programmatically in the future.

## Current Direction

The completed challenges have progressed through:

- Foundations
- Metadata
- Configuration and library architecture
- Library features
- Persistence and database integration
- Four integration milestones

The **Persistence** phase is complete, culminating in **Challenge 044 – Persistent Library Milestone**.

This phase introduced JSON and SQLite persistence, relational database repositories, database-backed search, incremental file scanning, filesystem watcher updates, reconciliation, and transactional MP3+CDG companion persistence.

The **Application Architecture** phase is underway, with Challenges 045–051 completed.

Challenge 045 introduced asynchronous entry points for media file discovery and library processing using `Task.Run()` and `async`/`await`, while preserving the existing incremental scanning, reconciliation, and SQLite persistence functionality.

Challenge 046 introduced strongly typed progress reporting using `IProgress<ScanProgress>` and `Progress<ScanProgress>`. Callers can receive scanning stage notifications, file counts, filenames and calculated processing percentages without introducing dependencies on a specific presentation framework.

Challenge 047 introduced cooperative cancellation using `CancellationToken` and `CancellationTokenSource`. Cancellation is propagated throughout filesystem discovery, incremental file processing, library reconciliation, asynchronous orchestration and MP3+CDG companion synchronisation.

The cancellation implementation preserves previously committed database changes, prevents incomplete discovery results from triggering incorrect reconciliation and allows cancelled scans to be restarted using existing filesystem fingerprints.

Challenge 048 introduced strongly typed application lifecycle events using delegates and `EventHandler<T>`. Independent subscribers can receive notifications when library scans start, complete, are cancelled or fail.

The implementation introduced dedicated event argument classes, multiple event subscriptions, explicit unsubscription, subscription lifetime management using `IDisposable` and synchronous subscriber exception isolation through individual event handler invocation.

Application lifecycle events complement the existing asynchronous scanning, progress reporting and cooperative cancellation mechanisms without introducing dependencies on a specific presentation framework.

Challenge 049 introduced explicit service contracts through `ILibraryScannerService` and `ILibraryScanOrchestrationService`.

The asynchronous library scanning coordinator now depends on interfaces rather than concrete service implementations. This reduces coupling, improves isolated testability and prepares the application architecture for dependency injection.

The existing scanning implementations retain their responsibilities and behaviour, while controlled service test doubles allow coordination, argument forwarding, discovery failure handling and pre-cancelled operations to be tested independently of actual file discovery and database persistence.

Challenge 050 introduced dependency injection using `Microsoft.Extensions.DependencyInjection`.

The Async Library Scanner demo now uses a central `ServiceConfiguration` extension method to register scanning services, repositories and persistence dependencies. `AsyncLibraryScanService` and `ILibraryScanOrchestrationService` use scoped lifetimes, while lower-level services are registered as transient.

The application resolves its scanning workflow through a service scope, with scope validation enabled to detect invalid root-provider resolution.

The demonstration now includes nine scenarios, preserving the existing asynchronous scanning, incremental processing, reconciliation, cancellation, recovery and application event behaviour.

The ninth scenario verifies that the DI-managed scanning workflow persists an MP3 karaoke track and its matching CDG companion under the correct library source.

Challenge 048 introduced 16 additional automated tests covering application lifecycle events and subscriber behaviour.

Challenge 049 introduced four additional tests covering interface-based service coordination, bringing the solution to 513 passing tests at that stage.

Challenge 050 introduced a dedicated `KaraokeCodingChallenges.AsyncLibraryScanner.Tests` project with four additional xUnit tests covering dependency resolution and scoped service lifetime behaviour.

The full .NET 10 solution build and regression test suite passed following the Challenge 050 implementation. All nine demonstration scenarios were also executed successfully.

Challenge 051 introduced performance profiling techniques using `Stopwatch`, SQLite query timing, execution plan inspection and managed allocation measurements with `GC.GetAllocatedBytesForCurrentThread()`.

A dedicated [Performance Profiling demo](../KaraokeCodingChallenges.PerformanceProfiling.Demo/README.md) measures file discovery, initial and unchanged library scans, SQLite repository operations and query execution using reusable database connections.

Scalability experiments were conducted with 500, 2,500, 10,000 and 25,000 simulated MP3 files. The results demonstrated broadly proportional execution times, substantial improvements from incremental scanning and the performance benefits of SQLite connection pooling.

SQLite query plan inspection confirmed that file-path lookups use the existing automatically generated unique index. Managed allocation measurements also demonstrated relatively stable allocation costs per operation across the tested dataset sizes.

No production performance optimisations were introduced. Potential improvements to database access patterns and more detailed scanning-stage profiling remain subjects for future investigation.

Challenge 051 was completed following successful Release build validation, demonstration execution and full solution regression testing.

The next planned challenge is **Challenge 052 – Broader Unit & Integration Testing**, followed by **Challenge 053 – Application Architecture Milestone**.

Later challenges will introduce playback architecture, MVVM, desktop UI development, and a small music and karaoke player prototype.

The roadmap is expected to continue evolving as the challenges progress and earlier implementations influence later design decisions.

## Challenge Dependency Map

Shows how challenges build on earlier work. Dark nodes represent milestones. Solid arrows connect dependencies within a phase; dashed arrows connect dependencies between phases.

The roadmap JSON remains the authoritative source.

![Challenge dependency map](challenge-dependencies.svg)

[Open full-size diagram](challenge-dependencies.svg) ·
[View DOT source](challenge-dependencies.dot)

### Regenerating the Dependency Map

The dependency diagram is generated from the DOT source using Graphviz.

The SVG can be regenerated using the [Graphviz Online Editor](https://www.devtoolsdaily.com/graphviz/) without installing Graphviz locally.

1. Open `challenge-dependencies.dot`.
2. Copy the complete DOT source into the online editor.
3. Verify that the diagram renders correctly.
4. Export the diagram as SVG.
5. Replace `challenge-dependencies.svg` with the exported file.

Both the DOT source and generated SVG should be updated when challenge dependencies change.

## Historical Roadmaps

Previous roadmap versions are retained in the [`archive`](archive/) directory as snapshots of how the learning plan evolved.

- [`challenge-roadmap-v1.0.csv`](archive/challenge-roadmap-v1.0.csv)
- [`challenge-roadmap-v1.1.csv`](archive/challenge-roadmap-v1.1.csv)
- [`challenge-roadmap-v1.2.csv`](archive/challenge-roadmap-v1.2.csv)

These files are historical references and are not updated when the current roadmap changes.

## Roadmap Versioning

A new roadmap version may be created when there is a meaningful change to the planned challenge sequence, scope, structure, or overall learning direction.

Completing an individual challenge does not necessarily require a new roadmap version. Its status can be updated in the current roadmap unless completing the challenge also results in broader roadmap changes.
