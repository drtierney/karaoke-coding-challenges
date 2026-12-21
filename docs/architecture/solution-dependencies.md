# Solution Project Dependencies

## Purpose

This document provides a high-level overview of project dependencies within the C# Karaoke Challenges solution.
It supports architectural maintenance, dependency reviews and preparation for future application development.
The diagrams describe the current implementation rather than a proposed architecture.

## Scope

The solution contains projects developed throughout the educational challenge roadmap.
To keep this documentation maintainable, the overview shows representative project relationships rather than every dependency.
More detailed diagrams document individual areas of the solution.

## High-Level Dependency Diagram

```mermaid
---
config:
  layout: elk
---
flowchart LR
    subgraph Entry["Application Entry Points"]
        Demo["AsyncLibraryScanner.Demo"]
        Milestone["PersistentLibraryMilestone"]
    end

    subgraph Application["Application Services"]
        Incremental["IncrementalScanning"]
        Scan["MediaScanService"]
        Search["MediaLibrarySearch"]
    end

    subgraph Infrastructure["Infrastructure"]
        Scanner["LibraryScanner"]
        Reader["MetadataReader"]
        Database["MediaLibraryDatabase"]
    end

    subgraph Shared["Shared Models and Components"]
        Metadata["MediaMetadata"]
        Result["ScanResult"]
        Library["MediaLibrary"]
        Track["MediaTrack"]
    end

    Demo --> Incremental
    Demo --> Scanner
    Demo --> Database
    Demo --> Reader

    Milestone --> Incremental
    Milestone --> Database
    Milestone --> Reader

    Incremental --> Scanner
    Incremental --> Scan
    Incremental --> Reader
    Incremental --> Database

    Scan --> Reader
    Scan --> Result

    Search --> Database
    Database --> Metadata
    Database --> Result
    Reader --> Metadata
    Result --> Metadata
    Library --> Track
```

## Architectural Groupings

Projects are broadly classified into:

- Application entry points and milestone applications.
- Application services and orchestration.
- Shared models and reusable functionality.
- Persistence and infrastructure.
- Test projects.

These are conceptual groupings rather than strictly enforced architectural layers.
Some projects contain responsibilities spanning more than one group.

## Diagram Conventions

- Each node represents a .NET project.
- Arrows represent direct project references.
- An arrow from A to B means A depends on B.
- Groupings represent conceptual responsibilities.
- Transitive dependencies are not shown automatically.
- Omitted projects and relationships are not implied to be absent from the solution.

The authoritative source for project dependencies is the collection of `.csproj` files.

## Architectural Observations

The current solution demonstrates several useful dependency characteristics:

- Shared media models are reused by multiple projects.
- Application services coordinate scanning and persistence operations.
- Infrastructure projects provide filesystem, metadata and database functionality.
- Demo and milestone applications integrate functionality introduced throughout the challenge roadmap.

Some application services depend directly on concrete persistence implementations.
These relationships are reviewed separately under technical maintenance items concerning coupling and abstraction usage.

## Relationship to the Challenge Roadmap

The educational challenge dependency diagram describes learning progression and challenge prerequisites.
This document describes actual .NET project references.
The two diagrams serve different purposes and should remain separate.

## Maintenance

Update this document when significant project dependency changes affect the architectural overview.
Minor implementation changes do not necessarily require diagram updates.

Detailed dependency relationships should be maintained in the relevant architecture documents.