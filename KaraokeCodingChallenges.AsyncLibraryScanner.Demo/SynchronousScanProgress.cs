using KaraokeCodingChallenges.IncrementalScanning.Models;

namespace KaraokeCodingChallenges.AsyncLibraryScanner.Demo;

public sealed class SynchronousScanProgress : IProgress<ScanProgress>
{
    private readonly Action<ScanProgress> _handler;

    public SynchronousScanProgress(Action<ScanProgress> handler)
    {
        _handler = handler;
    }

    public void Report(ScanProgress value)
    {
        _handler(value);
    }
}
