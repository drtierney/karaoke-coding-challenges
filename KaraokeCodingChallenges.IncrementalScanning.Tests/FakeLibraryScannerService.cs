using KaraokeCodingChallenges.LibraryScanner;

namespace KaraokeCodingChallenges.IncrementalScanning.Tests;

internal sealed class FakeLibraryScannerService : ILibraryScannerService
{
    // Store the predefined file paths.
    private readonly List<string> _filePaths;

    // Expose properties for recording method calls.
    public int ScanAsyncCallCount { get; private set; }
    public string? ReceivedFolderPath { get; private set; }
    public CancellationToken ReceivedCancellationToken { get; private set; }
    public Exception? ExceptionToThrow { get; set; }

    // Implement the constructor.
    public FakeLibraryScannerService(IEnumerable<string> filePaths)
    {
        _filePaths = filePaths.ToList();
    }

    // Implement Scan().
    public List<string> Scan(
        string? folderPath,
        CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException();
    }

    // Implement ScanAsync().
    public Task<List<string>> ScanAsync(
        string? folderPath,
        CancellationToken cancellationToken = default)
    {
        ScanAsyncCallCount++;

        ReceivedFolderPath = folderPath;
        ReceivedCancellationToken = cancellationToken;

        if (ExceptionToThrow is not null)
        {
            return Task.FromException<List<string>>(ExceptionToThrow);
        }

        return Task.FromResult(_filePaths);
    }
}
