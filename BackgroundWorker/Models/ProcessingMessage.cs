namespace BackgroundWorker.Models;

public class ProcessingMessage
{
    public Guid DocumentId { get; set; }
    public string FilePath { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
}