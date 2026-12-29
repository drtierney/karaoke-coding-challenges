
# Interface and Abstraction Review

## Purpose

This document records the findings of TM-03.04 – Review interface and abstraction usage.

The review evaluates whether existing interfaces and concrete service dependencies provide appropriate levels of abstraction, testability and maintainability.

The objective is to identify meaningful improvements without introducing unnecessary architectural complexity.

## Scope

The investigation covers:

- Existing application, metadata and persistence interfaces.
- Interface responsibilities and naming.
- Interface implementations and consumers.
- Selected concrete dependencies used by scanning and persistence services.
- Dependency injection and testing implications.
- Opportunities to improve or simplify abstraction usage.

This review does not introduce new interfaces, change repository contracts or restructure service responsibilities.

Broader responsibility and coupling concerns remain within TM-03.01 and TM-03.03.

## Review Approach

Interfaces were identified through searches of C# source files, excluding build output directories.

Their declarations, implementations, consumers and dependency injection registrations were examined.

Selected concrete service implementations and existing test method inventories were also reviewed.

Findings are classified as:

| Classification | Meaning |
| --- | --- |
| Retain | Existing abstraction provides sufficient value. |
| Improve | Existing abstraction usage could be improved. |
| Introduce | A new abstraction may provide meaningful value. |
| Consolidate | Multiple abstractions could potentially be combined. |
| Remove | An abstraction may no longer justify its complexity. |
| No action | Current concrete or interface-based design is appropriate. |

Conditional recommendations are not approved implementation changes.

## Interface Inventory

Six interfaces were identified in the reviewed source files.

| Interface | Project | Classification |
| --- | --- | --- |
| `ILibraryScannerService` | LibraryScanner | Retain |
| `ILibraryScanOrchestrationService` | IncrementalScanning | Retain |
| `IMetadataReader` | MetadataReader | Retain |
| `IMediaTrackRepository` | MediaLibraryDatabase | Improve |
| `IKaraokeFileRepository` | MediaLibraryDatabase | Retain |
| `ILibrarySourceRepository` | MediaLibraryDatabase | Retain |

No existing interface was found to justify immediate removal or consolidation.

The inventory covers explicitly declared interfaces and does not include every framework interface or possible abstract base class.

## Scanning and Orchestration Interfaces

### ILibraryScannerService

The interface exposes synchronous and asynchronous filesystem scanning operations.

`LibraryScannerService` provides the production implementation.

`AsyncLibraryScanService` consumes the interface, while a test fake supports isolated asynchronous scanning tests.

**Classification:** Retain.

Both scanning methods represent related capabilities.

Separating synchronous and asynchronous contracts was considered but would introduce additional interfaces and dependency injection registrations without a demonstrated production benefit.

### ILibraryScanOrchestrationService

The interface exposes reconciliation and synchronous and asynchronous library processing operations.

`LibraryScanOrchestrationService` provides the production implementation.

`AsyncLibraryScanService` depends on this contract, and test fakes support isolated orchestration coordination tests.

**Classification:** Retain.

The existing contract provides meaningful test substitution.

Interface segregation was considered, but splitting the contract is not currently justified.

Unused synchronous methods in narrowly scoped test fakes throw `NotSupportedException`. This is acceptable for their current test usage, although those fakes are not complete substitutes for every interface operation.

## Metadata Abstraction

### IMetadataReader

`IMetadataReader` exposes a focused metadata-reading contract:

`EmbeddedMetadata Read(string filePath)`

`TagLibMetadataReader` provides the production implementation.

Multiple demo and test implementations support predefined metadata, failure simulation, cancellation scenarios and call-count verification.

The interface prevents consumers from depending directly on TagLib-specific APIs.

**Classification:** Retain.

The abstraction has demonstrated value for test isolation and implementation independence.

No changes are recommended.

## Persistence Abstractions

### P-01 – Inconsistent MediaTrack Repository Usage

**Classification:** Improve.

`IMediaTrackRepository` is used by `ScannedTrackPersistenceService` and `WatchedLibraryUpdateService`.

However, `IncrementalScanService` and `LibraryScanOrchestrationService` depend directly on `MediaTrackRepository`.

The reviewed repository calls in these two services use methods already exposed by `IMediaTrackRepository`.

This is a design inconsistency rather than a confirmed functional defect.

**Recommendation:**

- Prefer `IMediaTrackRepository` in the two affected service constructors.
- Update dependency injection registrations where required.
- Preserve the existing SQLite repository implementation.
- Validate compatibility through unit and integration testing.
- Record implementation work separately from TM-03.04.

Changing constructor dependency types should not alter persistence behaviour when the same concrete implementation is supplied.

The implementation and validation impact has not yet been established.

### P-02 – Library Source Repository Abstraction

**Classification:** Retain.

`ILibrarySourceRepository` exposes CRUD operations using application-specific library source records.

`LibrarySourceRepository` implements the interface.

Existing demos and tests generally instantiate the concrete implementation, and no interface-typed consumers were identified during the search.

Nevertheless, the contract provides a reasonable persistence boundary for future application services managing configured library sources.

**Recommendation:**

Retain the interface and prefer it when introducing application-level consumers.

Do not refactor existing demos or database integration tests merely to increase interface usage.

### IKaraokeFileRepository

**Classification:** Retain.

`IKaraokeFileRepository` is consumed by orchestration and karaoke persistence services.

Alternative implementations are used in testing, including failure and cancellation scenarios.

The abstraction therefore provides demonstrated substitution and testing benefits.

No immediate implementation changes are recommended.

### P-03 – SQLite Transaction Parameters

**Classification:** No action.

`IMediaTrackRepository` and `IKaraokeFileRepository` expose SQLite connection and transaction types in selected operations.

These contracts are not database-independent.

However, the explicit parameters allow coordinated persistence operations to participate in existing SQLite transactions.

**Decision:**

Retain explicit transaction handling.

A provider-independent transaction abstraction or unit-of-work pattern is not justified by current requirements.

Reconsider if alternative persistence providers become necessary or transaction coordination becomes difficult to maintain.

## Selected Concrete Dependencies

### A-01 – FileChangeDetector

**Classification:** No action.

`FileChangeDetector` compares file fingerprints and returns a change status.

Its implementation is stateless, deterministic and independent of external resources.

The concrete implementation can be used directly in tests without filesystem or database access.

Introducing an interface would provide little immediate benefit.

**Recommendation:** Retain the concrete dependency.

### A-02 – FileFingerprintProvider

**Classification:** Introduce – conditional.

`FileFingerprintProvider` reads filesystem state using `File.Exists` and `FileInfo`.

An `IFileFingerprintProvider` abstraction could allow scanning decisions to be tested using predefined fingerprints without creating temporary files.

However, existing filesystem-backed tests can also provide useful verification of actual file behaviour.

**Recommendation:**

Retain the concrete implementation for now.

Reconsider an interface during Challenge 052 if filesystem-dependent test setup proves unnecessarily complex, slow or unreliable.

### A-03 – LibraryReconciliationPersistenceService

**Classification:** Introduce – conditional.

`LibraryScanOrchestrationService` directly depends on `LibraryReconciliationPersistenceService`.

The persistence service applies reconciliation results through SQLite transactions.

An interface exposing `Apply(LibraryReconciliationResult result)` could allow isolated testing of orchestration decisions and persistence failure propagation.

However, existing tests already cover substantial reconciliation, cancellation, progress reporting and transactional persistence behaviour.

The reviewed test inventory included:

- 11 main orchestration test methods.
- 19 cancellation test methods.
- 5 progress reporting test methods.
- 7 reconciliation persistence test methods.

These counts were derived from source declarations, not from executing tests or verifying every assertion.

**Recommendation:**

Do not introduce a new persistence interface during TM-03.04.

Reassess during Challenge 052 if specific isolated test scenarios are difficult to implement using the existing dependencies.

Retain SQLite integration tests to verify actual transactional behaviour.

## Dependency Injection Considerations

Challenge 050 introduced centralised service registration in `AsyncLibraryScanner.Demo/ServiceConfiguration.cs`.

The configuration contains both interface-based and concrete registrations.

This mixture is not inherently inappropriate.

Interfaces should be preferred where they provide meaningful consumer independence, substitution or testability.

Simple, deterministic services may remain concrete.

The primary registration improvement identified is aligning `IMediaTrackRepository` usage with the affected scanning service dependencies.

Any implementation should preserve appropriate service lifetimes and existing runtime behaviour.

## Testing Considerations

The reviewed test suite includes interface-based fakes and SQLite-backed integration tests.

These approaches are complementary.

Unit tests can verify service decisions, coordination and failure handling.

Integration tests remain necessary for database constraints, SQL operations, transactions and persisted state.

Replacing real persistence tests with mocks or fakes is not recommended.

Challenge 052 should consider the conditional abstraction findings when identifying meaningful coverage gaps.

## Recommendations and Follow-up

| Finding | Recommendation | Follow-up |
| --- | --- | --- |
| P-01 | Standardise `IMediaTrackRepository` consumption | Separate maintenance implementation item |
| P-02 | Retain `ILibrarySourceRepository` | No immediate change |
| P-03 | Keep explicit SQLite transactions | Revisit only if requirements change |
| A-01 | Retain concrete `FileChangeDetector` | No action |
| A-02 | Consider fingerprint provider abstraction if justified | Challenge 052 consideration |
| A-03 | Consider reconciliation persistence abstraction if justified | Challenge 052 consideration |

Existing scanning, orchestration, metadata and karaoke repository interfaces should be retained.

No additional interfaces are proposed for immediate implementation.

No removals or consolidations were justified by the evidence reviewed.

## Limitations

The investigation focused on selected interfaces, consumers, service implementations and tests.

The review did not include:

- A complete static analysis of all C# dependencies.
- Execution of the test suite.
- Performance measurement or profiling.
- Implementation of recommended changes.
- A full review of service responsibilities or project coupling.

Findings requiring further implementation must be verified against the repository version in use at that time.

## Related Work

- TM-03.01 – Review service responsibilities and separation of concerns.
- TM-03.02 – Review dependency direction between projects.
- TM-03.03 – Identify unnecessary coupling between services.
- TM-04.02 – Review shared test infrastructure and fixtures.
- Challenge 049 – Service Interfaces.
- Challenge 050 – Dependency Injection.
- Challenge 052 – Broader Unit & Integration Testing.
- Challenge 053 – Application Architecture Milestone.

## Maintenance

Review these findings when relevant interfaces, repository contracts or service registrations change.

Update architectural documentation only when implementation changes materially affect the documented decisions.

The GitHub Technical Improvement Backlog remains the authoritative source for separately tracked implementation work.
