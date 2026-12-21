
# Media Feature Project Dependencies

## Purpose

This document describes the project dependencies associated with media library management, playlists, playback, smart lists, searching and related functionality.
It supports architectural maintenance, dependency reviews and preparation for future desktop application development.
The diagrams represent the current implementation rather than a proposed architecture.

## Scope

This document focuses on reusable media feature projects, their relationships with shared models and integration through the `SearchPlaylistMilestone` application.
Test and demo projects are excluded to keep the diagrams focused.
The diagrams show selected direct project references rather than every dependency in the solution.

## Media Feature Dependency Diagram

```mermaid
---
config:
  layout: elk
---
flowchart LR
    subgraph Processing["Media Processing"]
        Processor["MediaLibraryProcessor"]
        Filtering["MediaLibraryFiltering"]
        Duplicates["DuplicateDetection"]
        Sorting["TrackSorting"]
        Queries["MediaLibraryQueries"]
    end

    subgraph Features["Media Features"]
        Playlist["Playlist"]
        PlaylistFile["PlaylistFile"]
        Playback["Playback"]
        History["PlaybackHistory"]
        SmartLists["SmartLists"]
        Favourites["Favourites"]
    end

    subgraph Models["Shared Media Models"]
        Library["MediaLibrary"]
        Track["MediaTrack"]
    end

    Processor --> Filtering
    Processor --> Duplicates
    Processor --> Sorting
    Processor --> Track

    Filtering --> Track
    Duplicates --> Track
    Sorting --> Library
    Sorting --> Track
    Queries --> Library
    Queries --> Track

    Playlist --> Track
    PlaylistFile --> Playlist
    PlaylistFile --> Track
    Playback --> Track
    SmartLists --> Track
    Library --> Track
```

## Architectural Groupings

### Media Processing

`MediaLibraryProcessor` combines media filtering, duplicate detection and track sorting functionality.
`MediaLibraryFiltering`, `DuplicateDetection`, `TrackSorting` and `MediaLibraryQueries` provide reusable operations over media library models.

### Media Features

`Playlist` and `PlaylistFile` provide playlist management and file import/export functionality.
`Playback` provides playback-related functionality using shared media track models.
`PlaybackHistory`, `SmartLists` and `Favourites` provide additional reusable features.

Some feature projects, including `Favourites` and `PlaybackHistory`, have no direct project references in the reviewed inventory.
This reflects their current project structure and does not imply that they operate independently at runtime.

### Shared Media Models

`MediaLibrary` depends on `MediaTrack`.
Multiple processing and feature projects depend directly on these shared models.

This reuse allows features to share a consistent representation of media tracks without introducing direct dependencies between unrelated features.

## Milestone Integration Dependency Diagram

The `SearchPlaylistMilestone` project integrates functionality introduced across earlier challenges.
Its relatively large number of dependencies reflects its role as an application integration point rather than necessarily indicating inappropriate coupling.

```mermaid
---
config:
  layout: elk
---
flowchart TD
    subgraph Entry["Application Integration"]
        Milestone["SearchPlaylistMilestone"]
    end

    subgraph Library["Media Library and Scanning"]
        Configuration["Configuration"]
        Scanner["LibraryScanner"]
        SourceRules["LibrarySourceRules"]
        MediaLibrary["MediaLibrary"]
        Metadata["MediaMetadata"]
        Scan["MediaScanService"]
        Reader["MetadataReader"]
        Result["ScanResult"]
    end

    subgraph Features["Playback and Playlist Features"]
        Track["MediaTrack"]
        Playback["Playback"]
        History["PlaybackHistory"]
        Playlist["Playlist"]
        PlaylistFile["PlaylistFile"]
        SmartLists["SmartLists"]
        Favourites["Favourites"]
        Sorting["TrackSorting"]
    end

    Milestone --> Configuration
    Milestone --> Scanner
    Milestone --> SourceRules
    Milestone --> MediaLibrary
    Milestone --> Metadata
    Milestone --> Scan
    Milestone --> Reader
    Milestone --> Result

    Milestone --> Track
    Milestone --> Playback
    Milestone --> History
    Milestone --> Playlist
    Milestone --> PlaylistFile
    Milestone --> SmartLists
    Milestone --> Favourites
    Milestone --> Sorting
```

## Diagram Conventions

- Each node represents a .NET project.
- Solid arrows represent direct project references.
- An arrow from A to B means A depends on B.
- Groupings describe conceptual responsibilities.
- Transitive dependencies are not shown automatically.
- Projects without outgoing arrows have no direct references shown in that diagram.
- Omitted projects and relationships are not implied to be absent from the solution.

The authoritative source for project dependencies is the collection of `.csproj` files.

## Architectural Observations

The reviewed project references demonstrate that:

- `MediaTrack` is a widely reused shared dependency.
- Media processing components depend on shared models and specialised feature projects.
- Playlist file handling depends on playlist functionality and shared track models.
- Playback and smart list functionality directly depend on `MediaTrack`.
- `Favourites` and `PlaybackHistory` have no direct project references in the reviewed inventory.
- The search and playlist milestone integrates multiple independent features without requiring those features to depend directly on each other.

No circular dependencies were detected in the project-reference inventory.
The observed relationships generally support reuse and separation of feature responsibilities.

## Relationship to Desktop Development

The future desktop application will integrate multiple existing features, including media library management, playlists, playback, smart lists and searching.
The existing project relationships provide a foundation for that integration.

The milestone application demonstrates how independently developed features can be composed into a broader application.
The eventual desktop composition root and service registrations are outside the scope of this document.

Architecture readiness for desktop development will be considered separately under TM-03.10.

## Maintenance

Update the diagrams when significant project-reference changes affect media feature relationships.
Keep milestone integration references separate from reusable feature dependencies to avoid unnecessary diagram complexity.
The `.csproj` files remain the authoritative source for the relationships documented here.
