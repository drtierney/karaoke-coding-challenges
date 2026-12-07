using KaraokeCodingChallenges.IncrementalScanning.Enums;
using KaraokeCodingChallenges.IncrementalScanning.Models;

namespace KaraokeCodingChallenges.IncrementalScanning.Tests;

public class ScanProgressTests
{
    [Theory]
    [InlineData(ScanStage.Discovering, 0, 0, 0.0)]
    [InlineData(ScanStage.Processing, 100, 0, 0.0)]
    [InlineData(ScanStage.Processing, 100, 25, 25.0)]
    [InlineData(ScanStage.Processing, 8, 1, 12.5)]
    [InlineData(ScanStage.Processing, 3, 2, 66.6667)]
    [InlineData(ScanStage.Processing, 100, 100, 100.0)]
    [InlineData(ScanStage.Processing, 0, 0, 0.0)]
    [InlineData(ScanStage.Completed, 0, 0, 100.0)]
    [InlineData(ScanStage.Completed, 100, 100, 100.0)]
    public void PercentageComplete_ReturnsExpectedPercentage(
        ScanStage stage,
        int totalFiles,
        int processedFiles,
        double expectedPercentage)
    {
        ScanProgress progress = new()
        {
            Stage = stage,
            TotalFiles = totalFiles,
            ProcessedFiles = processedFiles
        };

        Assert.Equal(
            expectedPercentage,
            progress.PercentageComplete,
            precision: 4);
    }

    [Fact]
    public void PercentageComplete_Returns100_WhenStageIsCompleted()
    {
        ScanProgress progress = new()
        {
            Stage = ScanStage.Completed,
            TotalFiles = 100,
            ProcessedFiles = 50
        };

        Assert.Equal(100.0, progress.PercentageComplete);
    }
}
