using KaraokeCodingChallenges.IncrementalScanning.Models;

namespace KaraokeCodingChallenges.IncrementalScanning.Tests;

public class AsyncLibraryScanServiceInterfaceTests
{
    [Fact]
    public async Task ScanLibraryAsync_WhenUsingFakeServices_ReturnsExpectedResultsAsync()
    {
        // Arrange
        const long SourceId = 1;

        string folderPath = Path.GetTempPath();

        string[] filePaths =
        [
            Path.Combine(folderPath, "song1.mp3"),
            Path.Combine(folderPath, "song2.mp3")
        ];

        LibraryReconciliationResult expectedReconciliation = new()
        {
            SourceId = SourceId,
            StoredTrackCount = 0,
            ScannedTrackCount = 2,
            ScanCompletedSuccessfully = true
        };

        IncrementalScanSummary expectedScan = new()
        {
            Total = 2,
            Added = 2
        };

        FakeLibraryScannerService scanner = new(filePaths);

        FakeLibraryScanOrchestrationService orchestrationService = new(expectedReconciliation, expectedScan);

        CountingMetadataReader metadataReader = new();

        AsyncLibraryScanService service = new(scanner, orchestrationService);

        // Act
        var (reconciliation, scan) = await service.ScanLibraryAsync(
            folderPath,
            SourceId,
            metadataReader);

        // Assert
        Assert.Equal(1, scanner.ScanAsyncCallCount);
        Assert.Equal(1, orchestrationService.ProcessLibraryAsyncCallCount);
        Assert.Same(expectedReconciliation, reconciliation);
        Assert.Same(expectedScan, scan);
    }

    [Fact]
    public async Task ScanLibraryAsync_WhenInvoked_ForwardsArgumentsToDependenciesAsync()
    {
        // Arrange
        const long SourceId = 99;
        const bool IsKaraoke = true;

        using CancellationTokenSource cancellationTokenSource = new();

        IProgress<ScanProgress> progress = new Progress<ScanProgress>();

        string folderPath = Path.GetTempPath();

        string[] filePaths =
        [
            Path.Combine(folderPath, "song1.mp3"),
            Path.Combine(folderPath, "song1.cdg"),
            Path.Combine(folderPath, "song2.mp3")
        ];

        LibraryReconciliationResult expectedReconciliation = new()
        {
            SourceId = SourceId,
            StoredTrackCount = 0,
            ScannedTrackCount = 2,
            ScanCompletedSuccessfully = true
        };

        IncrementalScanSummary expectedScan = new()
        {
            Total = 2,
            Added = 2
        };

        FakeLibraryScannerService scanner = new(filePaths);

        FakeLibraryScanOrchestrationService orchestrationService = new(expectedReconciliation, expectedScan);

        CountingMetadataReader metadataReader = new();

        AsyncLibraryScanService service = new(scanner, orchestrationService);

        // Act
        await service.ScanLibraryAsync(
            folderPath,
            SourceId,
            metadataReader,
            IsKaraoke,
            progress,
            cancellationTokenSource.Token);

        // Assert
        Assert.Equal(1, scanner.ScanAsyncCallCount);
        Assert.Equal(folderPath, scanner.ReceivedFolderPath);
        Assert.Equal(cancellationTokenSource.Token, scanner.ReceivedCancellationToken);

        Assert.Equal(1, orchestrationService.ProcessLibraryAsyncCallCount);
        Assert.Equal(SourceId, orchestrationService.ReceivedSourceId);
        Assert.Equal(filePaths, orchestrationService.ReceivedScannedPaths);
        Assert.True(orchestrationService.ReceivedDiscoveryCompletedSuccessfully);
        Assert.Same(metadataReader, orchestrationService.ReceivedMetadataReader);
        Assert.Equal(IsKaraoke, orchestrationService.ReceivedIsKaraoke);
        Assert.Same(progress, orchestrationService.ReceivedProgress);
        Assert.Equal(cancellationTokenSource.Token, orchestrationService.ReceivedCancellationToken);
    }

    [Fact]
    public async Task ScanLibraryAsync_WhenDiscoveryFails_DoesNotInvokeOrchestrationAsync()
    {
        // Arrange
        const long SourceId = 2;

        string folderPath = Path.GetTempPath();

        LibraryReconciliationResult expectedReconciliation = new();
        IncrementalScanSummary expectedScan = new();

        IOException expectedException = new("Simulated discovery failure.");

        FakeLibraryScannerService scanner = new([])
        {
            ExceptionToThrow = expectedException
        };

        FakeLibraryScanOrchestrationService orchestrationService = new(expectedReconciliation, expectedScan);

        CountingMetadataReader metadataReader = new();

        AsyncLibraryScanService service = new(scanner, orchestrationService);

        // Act & Assert
        IOException actualException =
            await Assert.ThrowsAsync<IOException>(
                () => service.ScanLibraryAsync(
                    folderPath,
                    SourceId,
                    metadataReader));

        Assert.Same(expectedException, actualException);
        Assert.Equal(1, scanner.ScanAsyncCallCount);
        Assert.Equal(0, orchestrationService.ProcessLibraryAsyncCallCount);
    }

    [Fact]
    public async Task ScanLibraryAsync_WhenPreCancelled_DoesNotInvokeDependenciesAsync()
    {
        // Arrange
        const long SourceId = 3;

        using CancellationTokenSource cancellationTokenSource = new();

        string folderPath = Path.GetTempPath();

        LibraryReconciliationResult expectedReconciliation = new();
        IncrementalScanSummary expectedScan = new();

        cancellationTokenSource.Cancel();

        FakeLibraryScannerService scanner = new([]);

        FakeLibraryScanOrchestrationService orchestrationService = new(expectedReconciliation, expectedScan);

        CountingMetadataReader metadataReader = new();

        AsyncLibraryScanService service = new(scanner, orchestrationService);

        // Act & Assert
        OperationCanceledException actualException =
            await Assert.ThrowsAsync<OperationCanceledException>(
                () => service.ScanLibraryAsync(
                    folderPath,
                    SourceId,
                    metadataReader,
                    cancellationToken: cancellationTokenSource.Token));

        Assert.Equal(cancellationTokenSource.Token, actualException.CancellationToken);
        Assert.Equal(0, scanner.ScanAsyncCallCount);
        Assert.Equal(0, orchestrationService.ProcessLibraryAsyncCallCount);
    }
}
