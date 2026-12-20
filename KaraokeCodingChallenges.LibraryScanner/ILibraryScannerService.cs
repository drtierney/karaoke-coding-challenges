namespace KaraokeCodingChallenges.LibraryScanner;

public interface ILibraryScannerService
{
    List<string> Scan(
        string? folderPath,
        CancellationToken cancellationToken = default);

    Task<List<string>> ScanAsync(
        string? folderPath,
        CancellationToken cancellationToken = default);
}
