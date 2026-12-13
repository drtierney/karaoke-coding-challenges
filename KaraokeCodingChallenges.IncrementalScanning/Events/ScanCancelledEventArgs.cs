namespace KaraokeCodingChallenges.IncrementalScanning.Events;

public sealed class ScanCancelledEventArgs : EventArgs
{
    public string FolderPath { get; }
    public long SourceId { get; }

    public ScanCancelledEventArgs(
        string folderPath, 
        long sourceId)
    {
        FolderPath = folderPath;
        SourceId = sourceId;
    }
}
