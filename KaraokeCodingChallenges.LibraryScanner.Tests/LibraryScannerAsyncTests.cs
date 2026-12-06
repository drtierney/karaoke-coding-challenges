
using KaraokeCodingChallenges.LibraryScanner;

namespace KaraokeCodingChallenges.LibraryScanner.Tests;

public class LibraryScannerAsyncTests
{
    [Fact]
    public async Task ScanAsync_WhenDirectoryDoesNotExist_ReturnsEmptyList()
    {
        // Arrange
        LibraryScannerService scanner = new();

        string folderPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());

        // Act
        var files = await scanner.ScanAsync(folderPath);

        // Assert
        Assert.Empty(files);
    }


    [Fact]
    public async Task ScanAsync_WhenDirectoryContainsSupportedFiles_ReturnsOnlySupportedFiles()
    {
        // Arrange
        string folderPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());

        Directory.CreateDirectory(folderPath);

        try
        {
            // Create supported and unsupported test files.
            File.WriteAllText(Path.Combine(folderPath, "song.mp3"), string.Empty);
            File.WriteAllText(Path.Combine(folderPath, "album.flac"), string.Empty);
            File.WriteAllText(Path.Combine(folderPath, "karaoke.cdg"), string.Empty);
            File.WriteAllText(Path.Combine(folderPath, "notes.txt"), string.Empty);
            File.WriteAllText(Path.Combine(folderPath, "cover.jpg"), string.Empty);

            // Act
            LibraryScannerService scanner = new();

            var files = await scanner.ScanAsync(folderPath);

            // Assert
            // Verify that only the supported files are returned.
            Assert.Equal(3, files.Count);
            Assert.Contains(Path.Combine(folderPath, "song.mp3"), files);
            Assert.Contains(Path.Combine(folderPath, "album.flac"), files);
            Assert.Contains(Path.Combine(folderPath, "karaoke.cdg"), files);
            Assert.DoesNotContain(Path.Combine(folderPath, "cover.jpg"), files);
            Assert.DoesNotContain(Path.Combine(folderPath, "notes.txt"), files);
        }
        finally
        {
            // Delete the temporary directory and its contents.
            if (Directory.Exists(folderPath))
            {
                Directory.Delete(folderPath, recursive: true);
            }
        }
    }


    [Fact]
    public async Task ScanAsync_ReturnsSameFilesAsSynchronousScan()
    {
        // Arrange
        string folderPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());

        string nestedFolderPath = Path.Combine(folderPath, "Nested");

        Directory.CreateDirectory(nestedFolderPath);

        try
        {
            // Create files in the root directory.
            File.WriteAllText(Path.Combine(folderPath, "song.mp3"), string.Empty);

            File.WriteAllText(Path.Combine(folderPath, "album.flac"), string.Empty);

            File.WriteAllText(Path.Combine(folderPath, "notes.txt"), string.Empty);

            // Create files in the nested directory.
            File.WriteAllText(Path.Combine(nestedFolderPath, "track.opus"), string.Empty);

            File.WriteAllText(Path.Combine(nestedFolderPath, "karaoke.cdg"), string.Empty);

            File.WriteAllText(Path.Combine(nestedFolderPath, "cover.jpg"), string.Empty);

            LibraryScannerService scanner = new();

            // Act
            List<string> synchronousFiles = scanner.Scan(folderPath);
            List<string> asynchronousFiles = await scanner.ScanAsync(folderPath);

            // Assert
            Assert.Equal(4, synchronousFiles.Count);
            Assert.Equal(4, asynchronousFiles.Count);

            // Verify that nested files were discovered.
            Assert.Contains(Path.Combine(nestedFolderPath, "track.opus"), asynchronousFiles);

            Assert.Contains(Path.Combine(nestedFolderPath, "karaoke.cdg"), asynchronousFiles);

            // Compare results without relying on enumeration order.
            Assert.Equal(synchronousFiles.OrderBy(path => path), asynchronousFiles.OrderBy(path => path));
        }
        finally
        {
            // Clean up the temporary directory.
            if (Directory.Exists(folderPath))
            {
                Directory.Delete(folderPath, recursive: true);
            }
        }
    }

}
