using KaraokeCodingChallenges.IncrementalScanning.Models;

namespace KaraokeCodingChallenges.IncrementalScanning.Events;

public sealed class ScanCompletedEventArgs : EventArgs
{
    public string FolderPath { get; }
    public long SourceId { get; }
    public LibraryReconciliationResult Reconciliation { get; }
    public IncrementalScanSummary Scan { get; }

    public ScanCompletedEventArgs(
        string folderPath, 
        long sourceId, 
        LibraryReconciliationResult reconciliation, 
        IncrementalScanSummary scan)
    {
        FolderPath = folderPath;
        SourceId = sourceId;
        Reconciliation = reconciliation;
        Scan = scan;
    }
}
