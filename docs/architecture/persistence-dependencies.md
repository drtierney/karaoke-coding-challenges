
# Persistence Project Dependencies

## Purpose

This document describes the project dependencies associated with media library persistence, database access and related application functionality.
It supports architectural maintenance, dependency reviews and preparation for dependency injection.
The diagrams represent the current implementation rather than a proposed architecture.

## Scope

This document focuses on persistence-related projects and selected application components that depend on them.
It shows direct project references between the selected projects and their supporting components.
Repository interfaces, concrete implementations and service-level dependencies are also examined to identify architectural boundaries and potential coupling.

## Project Dependency Diagram

```mermaid
---
config:
  layout: elk
---
flowchart LR
    subgraph Demos["Selected Demo Projects"]
        DatabaseDemo["MediaLibraryDatabase.Demo"]
        PersistenceDemo["LibraryPersistence.Demo"]
        SqliteDemo["Sqlite.Demo"]
    end

    subgraph Consumers["Application Consumers"]
        Incremental["IncrementalScanning"]
        Search["MediaLibrarySearch"]
    end

    subgraph Persistence["Persistence Projects"]
        Database["MediaLibraryDatabase"]
        LibraryPersistence["LibraryPersistence"]
        Sqlite["Sqlite"]
    end

    subgraph Shared["Supporting Projects"]
        Configuration["Configuration"]
        Pairing["KaraokeFilePairing"]
        Metadata["MediaMetadata"]
        Result["ScanResult"]
        Library["MediaLibrary"]
        Track["MediaTrack"]
    end

    Incremental --> Database
    Search --> Database

    Database --> Configuration
    Database --> Pairing
    Database --> Metadata
    Database --> Result

    LibraryPersistence --> Library
    LibraryPersistence --> Track

    Library --> Track
    Result --> Metadata

    DatabaseDemo --> Database

    PersistenceDemo --> LibraryPersistence
    PersistenceDemo --> Library
    PersistenceDemo --> Track

    SqliteDemo --> Sqlite
```

## Project Dependency Conventions

- Each node represents a .NET project.
- Arrows represent direct project references.
- An arrow from A to B means A depends on B.
- Groupings describe conceptual responsibilities.
- Transitive dependencies are not shown automatically.
- Omitted projects and relationships are not implied to be absent from the solution.
- Service-level dependencies and repository interfaces are not represented by these arrows.

The authoritative source for project dependencies is the collection of `.csproj` files.

## Architectural Groupings

### Application Consumers

`IncrementalScanning` coordinates library scanning and reconciliation operations that interact with persisted media records.
`MediaLibrarySearch` provides search functionality backed by the media library database.

### Persistence Projects

`MediaLibraryDatabase` provides database initialisation, record models, repositories, mapping and persistence services.
`LibraryPersistence` provides library persistence functionality using shared media library and track models.
`Sqlite` is a separate SQLite-focused project without direct project references in the reviewed inventory.

These projects are grouped by their persistence-related responsibilities rather than by a shared implementation dependency.

### Supporting Projects

The supporting projects provide configuration, karaoke file pairing, metadata, scan results and media library models.
Their relationships are represented only where direct project references exist.

### Demo Projects

Demo applications demonstrate the persistence functionality introduced through the challenge roadmap.
Their references to production implementations are expected because they act as application entry points.

## Project Dependency Observations

The reviewed project references demonstrate that:

- `IncrementalScanning` and `MediaLibrarySearch` directly reference `MediaLibraryDatabase`.
- `MediaLibraryDatabase` depends on configuration, metadata, scan result and karaoke file pairing projects.
- `LibraryPersistence` depends on shared media library and track projects.
- `Sqlite` does not have a direct project-reference relationship with `MediaLibraryDatabase`.
- The reviewed persistence projects do not directly reference `IncrementalScanning`.
- No circular project dependencies were detected in the solution dependency inventory.

These findings describe project-level relationships and do not establish whether individual services are appropriately decoupled.

## Repository Abstractions and Coupling

The database project contains repository interfaces and concrete implementations.
Some consuming services depend on repository interfaces, while others depend directly on concrete repository classes.
Certain repository interfaces also expose SQLite-specific types.

The following diagram illustrates selected constructor dependencies and repository interface implementations.

### Repository and Service Dependency Diagram

```mermaid
---
config:
  layout: elk
---
flowchart LR
    subgraph Consumers["Application Services"]
        Orchestration["LibraryScanOrchestrationService"]
        Incremental["IncrementalScanService"]
        Watched["WatchedLibraryUpdateService"]
    end

    subgraph Services["Persistence Services"]
        Scanned["ScannedTrackPersistenceService"]
        Karaoke["KaraokeLibraryPersistenceService"]
    end

    subgraph Implementations["Repository Implementations"]
        Track["MediaTrackRepository"]
        KaraokeRepo["KaraokeFileRepository"]
    end

    subgraph Contracts["Repository Interfaces"]
        ITrack["IMediaTrackRepository"]
        IKaraoke["IKaraokeFileRepository"]
    end

    Orchestration --> Track
    Orchestration --> Incremental
    Orchestration --> IKaraoke

    Incremental --> Track
    Incremental --> Scanned
    Incremental --> Karaoke

    Watched --> ITrack
    Watched --> Scanned

    Scanned --> ITrack
    Karaoke --> IKaraoke
    Karaoke --> Scanned

    Track -. implements .-> ITrack
    KaraokeRepo -. implements .-> IKaraoke
```

### Service Dependency Conventions

- Each node represents a C# interface or concrete class.
- Solid arrows represent constructor dependencies.
- An arrow from A to B means A receives B through its constructor.
- Dashed arrows labelled `implements` represent interface implementation.
- The diagram shows selected dependencies rather than every constructor parameter.
- Service dependencies should not be confused with `.csproj` references.

The authoritative source for service dependencies is the corresponding C# implementation and interface declarations.

### Service Dependency Observations

The reviewed implementation demonstrates that:

- `LibraryScanOrchestrationService` and `IncrementalScanService` depend directly on `MediaTrackRepository`.
- `WatchedLibraryUpdateService` and `ScannedTrackPersistenceService` depend on `IMediaTrackRepository`.
- `LibraryScanOrchestrationService` and `KaraokeLibraryPersistenceService` depend on `IKaraokeFileRepository`.
- `MediaTrackRepository` implements `IMediaTrackRepository`.
- `KaraokeFileRepository` implements `IKaraokeFileRepository`.
- `KaraokeLibraryPersistenceService` depends on `ScannedTrackPersistenceService` for track persistence operations.

The existing interfaces demonstrate that abstraction-based dependencies are already supported.
However, repository abstractions are not used consistently across the scanning and persistence services.

Both `IMediaTrackRepository` and `IKaraokeFileRepository` expose SQLite-specific types through transaction-related method signatures.
Using these interfaces reduces coupling to concrete repository implementations but does not establish a database-independent persistence boundary.

These observations identify potential architectural improvement opportunities rather than confirmed functional defects.

## Related Maintenance Items

The findings are relevant to the following existing maintenance items:

- TM-03.01 – Review service responsibilities and separation of concerns.
- TM-03.03 – Identify unnecessary coupling between services.
- TM-03.04 – Review interface and abstraction usage.

Further investigation into repository abstraction placement, implementation coupling and service responsibilities should take place under the relevant maintenance items.

No changes to repository contracts, service constructors or project structure are proposed as part of TM-03.02.

## Relationship to Dependency Injection

Challenge 049 introduced interface-based coordination for library scanning and orchestration.
Challenge 050 will introduce dependency injection registration, service lifetimes and a composition root.

The existing persistence implementations require appropriate construction and configuration.
Some services depend on interfaces, while others require concrete implementations.
Connection strings and constructor overloads will also require consideration when configuring dependency injection.

This document does not prescribe dependency injection registrations, service lifetimes or architectural restructuring.

## Maintenance

Update the project dependency diagram when significant project-reference changes affect persistence-related components.
Update the service dependency diagram when relevant constructor dependencies or repository interface relationships change.
Keep project-level dependencies distinct from service-level implementation relationships.

The `.csproj` files and C# implementations remain the authoritative sources for the relationships documented here.
