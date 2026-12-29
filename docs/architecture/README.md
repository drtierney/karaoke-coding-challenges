
# Architecture Documentation

## Purpose

This directory contains architectural documentation for the C# Karaoke Challenges solution.
It provides an overview of project dependencies, component relationships and architectural boundaries.
The documentation supports technical maintenance, dependency reviews and future application development.

The diagrams describe the current implementation unless explicitly identified as proposed architecture.

## Dependency Documentation

| Document | Description |
| --- | --- |
| [Solution Project Dependencies](solution-dependencies.md) | High-level overview of the solution's project dependencies and architectural groupings. |
| [Library Scanning Dependencies](library-scanning-dependencies.md) | Dependencies involved in library discovery, metadata extraction, incremental scanning and persistence. |
| [Persistence Dependencies](persistence-dependencies.md) | Persistence-related project references, repository interfaces and service dependencies. |
| [Media Feature Dependencies](media-feature-dependencies.md) | Relationships between media library functionality, playlists, playback, smart lists and milestone integration. |
| [Interface and Abstraction Review](interface-abstraction-review.md) | Review of interface responsibilities, abstraction usage, dependency injection and testing implications. |

Each document focuses on a particular architectural area to keep the diagrams understandable and maintainable.

## Diagram Conventions

The architecture diagrams use Mermaid embedded in Markdown.
This allows diagrams to be reviewed and maintained alongside the implementation using Git and GitHub.

### Project Dependencies

- Each node represents a .NET project.
- Solid directional arrows represent direct project references.
- An arrow from A to B means A depends on B.
- Project dependencies are defined by `ProjectReference` entries in `.csproj` files.
- Transitive dependencies are not shown automatically.
- Architectural groupings represent conceptual responsibilities rather than enforced boundaries.

### Service Dependencies

- Each node represents a C# class or interface.
- Solid directional arrows represent constructor dependencies.
- An arrow from A to B means A receives B through its constructor.
- Dashed arrows labelled `implements` represent interface implementation.
- Service dependencies are established by the relevant C# implementations and interface declarations.

### General Conventions

- Diagrams describe the current implementation unless explicitly labelled otherwise.
- Diagrams may show selected relationships to preserve readability.
- Omitted projects or dependencies are not necessarily absent from the solution.
- Groupings do not automatically imply architectural boundaries enforced by the build.
- Diagram orientation may vary according to the relationships being illustrated.
- Mermaid's ELK layout is preferred where supported and compatible with GitHub rendering.

Project-level dependencies and service-level dependencies should be documented separately or clearly distinguished within the same document.

## Architecture Principles

The dependency review follows these general principles:

- Keep dependencies understandable and intentional.
- Prefer shared models and well-defined contracts where they provide meaningful value.
- Avoid circular project references.
- Prevent production components from depending on test or demo projects.
- Keep infrastructure dependencies visible and assess their architectural implications.
- Avoid introducing abstractions or restructuring projects without a demonstrated benefit.
- Preserve existing functionality and the educational challenge roadmap.

These principles guide architectural assessment rather than define a fully enforced layered architecture.

## Relationship to the Challenge Roadmap

The educational challenge roadmap documents learning progression, challenge prerequisites and implementation milestones.
The architecture documentation describes the actual relationships between projects, services and shared components.

These serve different purposes and should remain separate.

Architectural maintenance must not remove, replace or renumber existing challenges.

## Maintaining the Documentation

Update the relevant diagrams when significant architectural or dependency changes occur.
Verify project-reference relationships against the `.csproj` files and service relationships against their C# implementations.

When changing a diagram:

- Preserve the distinction between confirmed dependencies and conceptual relationships.
- Keep diagrams focused and avoid unnecessary complexity.
- Verify Mermaid rendering in GitHub.
- Review related documents for affected relationships.
- Keep the architecture README current when documents or shared conventions change.

Individual architecture documents may contain additional maintenance guidance specific to their components.

## Technical Maintenance

Architecture reviews are managed through the GitHub Technical Improvement Backlog.
Findings requiring implementation should be assessed under the appropriate maintenance item rather than introduced as unrelated changes.

The initial dependency documentation was established during TM-03.02 – Review dependency direction between projects.

Related maintenance areas include service responsibilities, implementation coupling, interface usage and desktop architecture readiness.

The GitHub repository and its project files remain the authoritative sources for the current implementation.

TM-03.04 reviewed existing interfaces and selected concrete dependencies. The findings and recommendations are documented in the [Interface and Abstraction Review](interface-abstraction-review.md).
