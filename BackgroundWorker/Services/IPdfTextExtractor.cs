namespace BackgroundWorker.Services;

public interface IPdfTextExtractor
{
    (string text, int pageCount) Extract(string filePath);
}