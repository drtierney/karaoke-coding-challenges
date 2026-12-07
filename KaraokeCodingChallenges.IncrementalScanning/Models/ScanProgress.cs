using KaraokeCodingChallenges.IncrementalScanning.Enums;

namespace KaraokeCodingChallenges.IncrementalScanning.Models;

public class ScanProgress
{
    public ScanStage Stage { get; init; }
    public int TotalFiles { get; init; }
    public int ProcessedFiles { get; init; }
    public string? CurrentFilePath { get; init; }

    public double PercentageComplete
    {
        get
        {
            if (Stage == ScanStage.Completed)
            {
                return 100;
            }

            if (TotalFiles == 0)
            {
                return 0;
            }

            return ((double)ProcessedFiles / TotalFiles) * 100;
        }
    }

}
