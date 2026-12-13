namespace KaraokeCodingChallenges.IncrementalScanning.Events;

public sealed class ScanFailedEventArgs : EventArgs
{
    public string FolderPath { get; }
    public long SourceId { get; }
    public Exception Exception { get; }

    public ScanFailedEventArgs(
        string folderPath, 
        long sourceId, 
        Exception exception)
    {
        FolderPath = folderPath;
        SourceId = sourceId;
        Exception = exception;
    }
}
