namespace KaraokeCodingChallenges.LibraryScanner
{
    public class LibraryScannerService : ILibraryScannerService
    {
        private static readonly HashSet<string> SupportedExtensions =
            new(StringComparer.OrdinalIgnoreCase)
            {
                ".mp3",
                ".opus",
                ".flac",
                ".cdg"
            };

        public List<string> Scan(
            string? folderPath, 
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            List<string> supportedFiles = [];

            if (!Directory.Exists(folderPath))
            {
                return supportedFiles;
            }

            IEnumerable<string> files = Directory.EnumerateFiles(
                folderPath,
                "*",
                SearchOption.AllDirectories);

            foreach (string file in files)
            {
                cancellationToken.ThrowIfCancellationRequested();

                string extension = Path.GetExtension(file);

                if (SupportedExtensions.Contains(extension))
                {
                    supportedFiles.Add(file);
                }
            }

            cancellationToken.ThrowIfCancellationRequested();

            return supportedFiles;
        }

        public Task<List<string>> ScanAsync(
            string? folderPath,
            CancellationToken cancellationToken = default)
        {
            return Task.Run(() => Scan(folderPath, cancellationToken), cancellationToken);
        }

        internal Dictionary<string, int> CountByExtension(List<string> files)
        {
            Dictionary<string, int> extensionCounts =
                new(StringComparer.OrdinalIgnoreCase);

            foreach (string file in files)
            {
                string extension = Path.GetExtension(file).ToLowerInvariant();

                extensionCounts.TryGetValue(extension, out int count);
                extensionCounts[extension] = count + 1;
            }

            return extensionCounts;
        }
    }
}
