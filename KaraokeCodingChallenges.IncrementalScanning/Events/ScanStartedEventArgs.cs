namespace KaraokeCodingChallenges.IncrementalScanning.Events;

public sealed class ScanStartedEventArgs : EventArgs
{
    public string FolderPath { get; }
    public long SourceId { get; }
    public bool IsKaraoke { get; }

    public ScanStartedEventArgs(
        string folderPath, 
        long sourceId, 
        bool isKaraoke)
    {
        FolderPath = folderPath;
        SourceId = sourceId;
        IsKaraoke = isKaraoke;
    }
}
