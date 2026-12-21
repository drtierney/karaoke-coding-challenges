# Library Scanning Project Dependencies

## Purpose

This document describes the project dependencies involved in library scanning, metadata extraction, incremental processing and persistence.
It supports architectural reviews, maintenance activities and preparation for dependency injection.
The diagrams represent the current implementation rather than a proposed architecture.

## Scope

This document focuses on the projects involved in discovering, scanning and persisting media library files.
It shows the direct project references between the selected scanning-related projects and their supporting components.
Service-level dependencies and constructor injection relationships may be documented separately.

## Project Dependency Diagram

```mermaid
---
config:
  layout: elk
---
flowchart LR
    subgraph Entry["Application Entry Point"]
        Demo["AsyncLibraryScanner.Demo"]
    end

    subgraph Orchestration["Scanning Orchestration"]
        Incremental["IncrementalScanning"]
    end

    subgraph Scanning["Discovery and Metadata Extraction"]
        Scanner["LibraryScanner"]
        ScanService["MediaScanService"]
        MetadataScanner["MediaMetadataScanner"]
        Reader["MetadataReader"]
    end

    subgraph Persistence["Persistence"]
        Database["MediaLibraryDatabase"]
    end

    subgraph Supporting["Supporting Components"]
        Metadata["MediaMetadata"]
        Result["ScanResult"]
        Configuration["Configuration"]
        Pairing["KaraokeFilePairing"]
    end

    Demo --> Incremental
    Demo --> Scanner
    Demo --> Reader
    Demo --> Database

    Incremental --> Scanner
    Incremental --> ScanService
    Incremental --> Reader
    Incremental --> Database

    ScanService --> MetadataScanner
    ScanService --> Reader
    ScanService --> Result

    MetadataScanner --> Metadata
    MetadataScanner --> Reader

    Reader --> Metadata
    Result --> Metadata

    Database --> Configuration
    Database --> Pairing
    Database --> Metadata
    Database --> Result
```

## Architectural Groupings

### Application Entry Point

`AsyncLibraryScanner.Demo` demonstrates the integration of asynchronous library scanning, orchestration, metadata extraction and persistence.
Its direct dependencies on implementation projects are expected because it acts as an application entry point.

### Scanning Orchestration

`IncrementalScanning` coordinates library reconciliation, incremental file processing and persistence operations.
It references projects responsible for filesystem discovery, metadata processing and database persistence.

### Discovery and Metadata Extraction

The scanning and metadata projects provide functionality for discovering supported files and extracting media information.
`MediaScanService` coordinates file-level scanning, using metadata extraction components and producing scan results.

### Persistence

`MediaLibraryDatabase` provides repository implementations, database models, mapping and persistence services.
It depends on supporting components but does not directly reference `IncrementalScanning`.

### Supporting Components

Shared projects provide metadata models, scan results, configuration models and karaoke file pairing functionality.
These dependencies are reused across multiple parts of the solution.

## Diagram Conventions

- Each node represents a .NET project.
- Arrows represent direct project references.
- An arrow from A to B means A depends on B.
- Groupings describe conceptual responsibilities.
- Transitive dependencies are not shown automatically.
- Service-level dependencies are not represented by these arrows.

The authoritative source for project dependencies is the collection of `.csproj` files.

## Architectural Observations

The reviewed project references demonstrate that:

- Scanning orchestration depends on discovery, metadata processing and persistence projects.
- Metadata-related projects reuse shared metadata models.
- Database persistence depends on supporting models and services.
- No reverse project reference from `MediaLibraryDatabase` to `IncrementalScanning` was identified.
- No circular dependencies were detected in the project-reference inventory.

Some orchestration services directly depend on concrete persistence implementations.
Existing repository interfaces provide abstraction opportunities, although certain contracts expose SQLite-specific types.

These observations are relevant to the following maintenance items:

- TM-03.01 – Review service responsibilities and separation of concerns.
- TM-03.03 – Identify unnecessary coupling between services.
- TM-03.04 – Review interface and abstraction usage.

## Relationship to Dependency Injection

Challenge 049 introduced interface-based coordination between library scanning and orchestration services.
Challenge 050 will introduce dependency injection registration, service lifetimes and a composition root.
This document describes project-level dependencies and does not prescribe dependency injection registrations or service lifetimes.

## Maintenance

Update this document when project-reference changes affect the library scanning architecture.
Review the relationships when introducing new scanning, metadata or persistence components.
Keep service-level implementation details in separate documentation where appropriate.