using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;

namespace BackgroundWorker.Services;

public class PdfTextExtractor(ILogger<PdfTextExtractor> logger) : IPdfTextExtractor
{
    public (string text, int pageCount) Extract(string filePath)
    {
        logger.LogInformation("Начало извлечения текста из файла: {FilePath}", filePath);

        using var document = PdfDocument.Open(filePath);

        var pageCount = document.NumberOfPages;
        var sb = new System.Text.StringBuilder();

        foreach (Page page in document.GetPages())
        {
            var pageText = string.Join(" ", page.GetWords().Select(w => w.Text));

            if (!string.IsNullOrWhiteSpace(pageText))
            {
                sb.AppendLine($"--- Страница {page.Number} ---");
                sb.AppendLine(pageText);
                sb.AppendLine();
            }
        }

        var text = sb.ToString().Trim();

        logger.LogInformation(
            "Извлечение завершено: {PageCount} стр., {CharCount} символов",
            pageCount, text.Length);

        return (text, pageCount);
    }
}