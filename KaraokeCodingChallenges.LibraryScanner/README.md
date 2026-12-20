# Challenges 002, 045, 047 and 049 - Karaoke Library Scanner

## Objective

Scan a directory and its subdirectories for supported music and karaoke files, with support for asynchronous discovery and cooperative cancellation.

## Requirements

- Scan a supplied directory recursively.
- Recognise MP3, OPUS, FLAC and CDG files.
- Ignore unsupported file types.
- Handle file extensions case-insensitively.
- Store matching file paths in a collection.
- Count supported files by extension.
- Display the scan results.
- Support asynchronous file discovery.
- Support cooperative cancellation during synchronous and asynchronous discovery.
- Preserve compatibility with existing callers.
- Expose synchronous and asynchronous file discovery through a service interface.

## Concepts Practised

- File and directory handling
- Collections
- Generics
- Dictionaries
- String comparison
- Filtering
- Recursive directory scanning
- Asynchronous programming
- Task-based asynchronous operations
- Lazy filesystem enumeration
- Cooperative cancellation
- Cancellation token propagation
- Interfaces
- Service contracts
- Dependency inversion

## What I Learned

- Using defensive coding to validate a directory before scanning it.
- Using the `System.IO` namespace to work with files, directories and file extensions.
- Using a `HashSet` for efficient membership checks.
- Using a dictionary to count occurrences of each file extension.
- Using `TryGetValue()` to update dictionary values.
- Using `Task.Run()` to offload synchronous filesystem discovery.
- Using `Directory.EnumerateFiles()` to discover files incrementally.
- Using optional cancellation tokens to preserve compatibility with existing callers.
- Using `ThrowIfCancellationRequested()` to observe cancellation at appropriate checkpoints.
- Forwarding cancellation tokens through synchronous and asynchronous methods.

## Notes

- I used a `HashSet` to store the supported file extensions for efficient lookups.
- I needed some guidance identifying the appropriate .NET methods for recursively scanning directories and retrieving file extensions.

## Improvements

- Add error handling for file access issues.
- Implement logging for debugging and monitoring.

## Sample Output

```text
Enter folder to scan:
D:\KaraokeTest

Scanning folder: D:\KaraokeTest

Supported files found: 6

Files:
10 - The Beatles - A Hard Days Night (1964).Flac
MØ - Final Song.mp3
Snakehips Feat Tinashe & Chance The Rapper - All My Friends (Clean).MP3
Bon Jovi - Livin On A Prayer.opus
07 - Womack and Womack - Teardrops.cdg
07 - Womack and Womack - Teardrops.mp3

Files by extension:
.flac: 1
.mp3: 3
.opus: 1
.cdg: 1
```

## Challenge 045 - Asynchronous Library Discovery

Challenge 045 extends the existing `LibraryScannerService` with an asynchronous entry point while preserving the original synchronous scanning behaviour.

### ScanAsync()

The `ScanAsync()` method returns a `Task<List<string>>` and uses `Task.Run()` to execute the existing `Scan()` method on a .NET ThreadPool thread.

The original implementation introduced in Challenge 045 was:

```csharp
public Task<List<string>> ScanAsync(string? folderPath)
{
    return Task.Run(() => Scan(folderPath));
}
```

This allows callers to await filesystem discovery without executing the synchronous directory traversal directly on the calling thread.

The existing `Scan()` method remains available, and both methods use the same file-discovery logic.

Challenge 047 subsequently extends both methods with optional cancellation tokens.

### Supported Files

Asynchronous discovery retains the original scanner's supported formats:

- MP3 (`.mp3`)
- OPUS (`.opus`)
- FLAC (`.flac`)
- CDG (`.cdg`)

File extensions are matched case-insensitively, and scanning includes subdirectories.

## Challenge 047 - Cancellation Support

Challenge 047 introduces cooperative cancellation throughout the library scanning workflow.

Both synchronous and asynchronous file discovery support an optional `CancellationToken`.

### Updated Method Signatures

```csharp
public List<string> Scan(
    string? folderPath,
    CancellationToken cancellationToken = default)
```

```csharp
public Task<List<string>> ScanAsync(
    string? folderPath,
    CancellationToken cancellationToken = default)
```

The cancellation token is optional, allowing existing callers to continue using both methods without modification.

### Incremental Filesystem Enumeration

The scanner uses `Directory.EnumerateFiles()` instead of `Directory.GetFiles()`.

`Directory.GetFiles()` retrieves the complete collection of matching paths before returning control to the caller.

`Directory.EnumerateFiles()` allows file paths to be retrieved incrementally, providing opportunities to observe cancellation between files during directory traversal.

Supported file extensions continue to be matched case-insensitively.

### Cancellation Checkpoints

The synchronous scanning method checks for cancellation:

- Before validating the supplied directory.
- During filesystem enumeration.
- After enumeration has completed and before returning the results.

Cancellation is observed using:

```csharp
cancellationToken.ThrowIfCancellationRequested();
```

When cancellation is requested, an `OperationCanceledException` is thrown rather than returning a partially discovered collection.

Checking cancellation before directory validation ensures that an already-cancelled operation reports cancellation consistently, even when the supplied directory is invalid or does not exist.

### Asynchronous Cancellation

The updated asynchronous entry point forwards the cancellation token to both `Task.Run()` and the synchronous scanning method.

```csharp
public Task<List<string>> ScanAsync(
    string? folderPath,
    CancellationToken cancellationToken = default)
{
    return Task.Run(
        () => Scan(folderPath, cancellationToken),
        cancellationToken);
}
```

Passing the token to `Task.Run()` allows cancellation to prevent scheduled work from starting.

Passing the same token to `Scan()` allows an active discovery operation to observe cancellation at its defined checkpoints.

### Usage

Synchronous discovery without cancellation:

```csharp
LibraryScannerService scanner = new();

List<string> files = scanner.Scan(folderPath);
```

Asynchronous discovery without cancellation:

```csharp
LibraryScannerService scanner = new();

List<string> files = await scanner.ScanAsync(folderPath);
```

Asynchronous discovery with cancellation support:

```csharp
LibraryScannerService scanner = new();

using CancellationTokenSource cancellationTokenSource = new();

try
{
    List<string> files = await scanner.ScanAsync(
        folderPath,
        cancellationTokenSource.Token);
}
catch (OperationCanceledException)
    when (cancellationTokenSource.IsCancellationRequested)
{
    Console.WriteLine("File discovery cancelled.");
}
```

The calling application can request cancellation through the token source while discovery is running.

Cancellation is cooperative and does not forcibly interrupt an active filesystem operation.

### Cancellation and Library Reconciliation

A cancelled discovery operation does not return an incomplete collection of discovered files.

This allows the higher-level asynchronous scanning workflow to stop before reconciliation begins.

Preventing reconciliation after cancelled discovery protects existing database records from being incorrectly marked unavailable because their corresponding files have not yet been discovered.

## Challenge 049 - Service Interfaces

Challenge 049 introduces `ILibraryScannerService` as an explicit service contract for synchronous and asynchronous file discovery.

### ILibraryScannerService

The interface defines two operations:

```csharp
public interface ILibraryScannerService
{
    List<string> Scan(
        string? folderPath,
        CancellationToken cancellationToken = default);

    Task<List<string>> ScanAsync(
        string? folderPath,
        CancellationToken cancellationToken = default);
}
```

`LibraryScannerService` implements this interface while retaining its existing file discovery and cancellation behaviour.

The internal `CountByExtension()` method remains outside the service contract because it is an implementation detail not required by consumers of the scanning service.

### Interface-Based Usage

Consumers can declare the scanning service using its interface while instantiating the existing concrete implementation.

```csharp
ILibraryScannerService scanner = new LibraryScannerService();

List<string> files = await scanner.ScanAsync(folderPath);
```

### Design Benefits

- Reduced coupling between file discovery and its consumers.
- An explicit contract for synchronous and asynchronous discovery.
- Separation of service contracts from implementation details.
- Support for alternative implementations and controlled test doubles.
- Compatibility with existing callers.

The existing discovery algorithm, supported file extensions and cancellation behaviour remain unchanged.

Service registration and dependency injection container configuration remain outside the scope of Challenge 049.

## Testing

Challenge 045 introduces a dedicated `KaraokeCodingChallenges.LibraryScanner.Tests` project using xUnit.

The three original automated tests verify:

- A missing directory returns an empty collection.
- Supported file extensions are discovered while unsupported files are ignored.
- Asynchronous discovery returns the same file paths as synchronous discovery, including files in subdirectories.

Challenge 047 introduces four additional tests verifying:

- Synchronous discovery throws an `OperationCanceledException` when the token is already cancelled.
- Cancellation takes precedence over invalid directory handling.
- Asynchronous discovery returns a cancelled task when the token is already cancelled.
- Asynchronous discovery completes normally when a non-cancelled token is supplied.

### Test Coverage Summary

| Challenge | Tests |
|---|---:|
| 045 - Asynchronous discovery | 3 |
| 047 - Cancellation support | 4 |
| Total | 7 |

All seven library scanner tests passed successfully.

To run the library scanner tests:

```powershell
dotnet test KaraokeCodingChallenges.LibraryScanner.Tests
```

To run the complete solution test suite:

```powershell
dotnet test
```

## Limitations

- **ThreadPool offloading:** `ScanAsync()` uses ThreadPool offloading rather than native asynchronous filesystem enumeration.
- **Cooperative cancellation:** Cancellation is observed at explicit checkpoints and does not forcibly interrupt an active filesystem operation.
- **Partial discovery results:** Cancelled discovery throws an exception rather than returning a partially discovered collection.
- **Progress reporting:** The library scanner does not report individual discovery progress. The higher-level orchestration workflow reports scanning stages.
- **Filesystem access:** Additional handling of filesystem access errors remains a potential future improvement.
- **Missing directories:** The scanner returns an empty collection for a directory that does not exist when cancellation has not been requested.
- **Cancellation testing:** Cancellation during active filesystem enumeration is not directly covered by deterministic automated tests.

The higher-level `AsyncLibraryScanService` separately validates the directory before starting discovery to protect persisted library records from incorrect missing-track reconciliation.

## Integration

`AsyncLibraryScanService` depends on `ILibraryScannerService` to discover supported media files before forwarding the results to `ILibraryScanOrchestrationService.ProcessLibraryAsync()`.

The same optional cancellation token is forwarded through the complete scanning workflow.

Challenge 049 replaces concrete service dependencies within `AsyncLibraryScanService` with interface-based dependencies while preserving the existing scanning behaviour.

All seven existing LibraryScanner tests continue to pass. Additional interface-based coordination tests are maintained in the IncrementalScanning test project.

The [Challenges 045–049 - Async Library Scanner Demo](../KaraokeCodingChallenges.AsyncLibraryScanner.Demo/README.md) demonstrates interface-based service construction alongside the existing asynchronous scanning, progress reporting, cancellation and application lifecycle event functionality.
