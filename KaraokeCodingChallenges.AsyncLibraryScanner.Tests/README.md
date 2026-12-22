
# Async Library Scanner Tests

## Overview

This project contains automated tests for the dependency injection configuration introduced in Challenge 050 – Dependency Injection.

The tests use xUnit and target .NET 10.

They verify that the application can construct its library scanning services through `Microsoft.Extensions.DependencyInjection` and that scoped service lifetimes behave correctly.

The configuration being tested is defined in `KaraokeCodingChallenges.AsyncLibraryScanner.Demo/ServiceConfiguration.cs`.

## Test Coverage

The `ServiceConfigurationTests` class contains four tests:

| Test | Purpose |
|---|---|
| `AddLibraryScanningServices_ResolvesAsyncLibraryScanService` | Verifies that the container can construct the asynchronous scanning service and its dependencies |
| `AddLibraryScanningServices_SameScope_ReturnsSameScannerInstance` | Verifies that the same scoped service instance is returned within a scope |
| `AddLibraryScanningServices_DifferentScopes_ReturnsDifferentScannerInstances` | Verifies that separate scopes receive different service instances |
| `AddLibraryScanningServices_RootProvider_ThrowsWhenResolvingScopedScanner` | Verifies that scope validation prevents resolving a scoped service directly from the root provider |

The tests configure the service container using `ServiceConfiguration.AddLibraryScanningServices()` and enable scope validation.

No SQLite database initialisation or actual media files are required because these tests focus on dependency resolution and service lifetimes rather than scanning behaviour.

## Running the Tests

From the repository root:

```powershell
dotnet test KaraokeCodingChallenges.AsyncLibraryScanner.Tests
```

To run the complete solution test suite:

```powershell
dotnet test KaraokeCodingChallenges.slnx
```

## Related Projects

- `KaraokeCodingChallenges.AsyncLibraryScanner.Demo` – Dependency injection configuration and scanning demonstrations.
- `KaraokeCodingChallenges.IncrementalScanning.Tests` – Existing scanning orchestration, progress reporting, cancellation and application event tests.

## Limitations

These tests validate dependency resolution and scoped service behaviour. They do not independently execute the scanning workflow or verify SQLite persistence.

The demonstration project provides a separate end-to-end scenario verifying that the DI-managed scanning workflow persists an MP3 karaoke track and its associated CDG companion.
