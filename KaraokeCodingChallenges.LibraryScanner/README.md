# Challenges 002 and 045 - Karaoke Library Scanner

## Objective

Scan a directory and its subdirectories for supported music and karaoke files.

## Requirements

- Scan a supplied directory recursively.
- Recognise MP3, OPUS, FLAC and CDG files.
- Ignore unsupported file types.
- Handle file extensions case-insensitively.
- Store matching file paths in a collection.
- Count supported files by extension.
- Display the scan results.

## Concepts Practised

- File and directory handling
- Collections
- Generics
- Dictionaries
- String comparison
- Filtering
- Recursive directory scanning

## What I Learned

- Using defensive coding to validate a directory before scanning it.
- Using the `System.IO` namespace to work with files, directories and file extensions.
- Using a `HashSet` for efficient membership checks.
- Using a dictionary to count occurrences of each file extension.
- Using `TryGetValue()` to update dictionary values.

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

## Challenge 045 - Asynchronous Library Discovery

Challenge 045 extends the existing `LibraryScannerService` with an asynchronous entry point while preserving the original synchronous scanning behaviour.

### ScanAsync()

The new `ScanAsync()` method returns a `Task<List<string>>` and uses `Task.Run()` to execute the existing `Scan()` method on a .NET ThreadPool thread.

```csharp
public Task<List<string>> ScanAsync(string? folderPath)
{
    return Task.Run(() => Scan(folderPath));
}
```

This allows callers to await filesystem discovery without executing the synchronous directory traversal directly on the calling thread.

The existing `Scan()` method remains available, and both methods use the same file-discovery logic.

### Supported Files

Asynchronous discovery retains the original scanner's supported formats:

- MP3 (`.mp3`)
- OPUS (`.opus`)
- FLAC (`.flac`)
- CDG (`.cdg`)

File extensions are matched case-insensitively, and scanning includes subdirectories.

### Testing

Challenge 045 introduces a dedicated `KaraokeCodingChallenges.LibraryScanner.Tests` project using xUnit.

The three automated tests verify:

- A missing directory returns an empty collection.
- Supported file extensions are discovered while unsupported files are ignored.
- Asynchronous discovery returns the same file paths as synchronous discovery, including files in subdirectories.

### Limitations

`ScanAsync()` uses ThreadPool offloading rather than native asynchronous filesystem enumeration.

The method does not currently support cancellation tokens or progress reporting.

The scanner returns an empty collection for a directory that does not exist. The higher-level `AsyncLibraryScanService` separately validates the directory before starting discovery to protect persisted library records from incorrect missing-track reconciliation.

### Integration

`AsyncLibraryScanService` uses `ScanAsync()` to discover supported media files before passing the results to `LibraryScanOrchestrationService.ProcessLibraryAsync()`.

The complete asynchronous workflow is demonstrated in [Challenge 045 – Async Library Scanner Demo](../KaraokeCodingChallenges.AsyncLibraryScanner.Demo/README.md).