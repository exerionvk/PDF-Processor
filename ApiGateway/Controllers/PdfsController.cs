using ApiGateway.Models;
using ApiGateway.Services;
using Microsoft.AspNetCore.Mvc;

namespace ApiGateway.Controllers;

[ApiController]
[Route("api/pdfs")]
public class PdfsController(
    IPdfRepository repository,
    IFileStorageService storage,
    IRabbitMqPublisher publisher,
    ILogger<PdfsController> logger) : ControllerBase
{
    private const long MaxFileSizeBytes = 50 * 1024 * 1024; // 50 МБ

    [HttpPost("upload")]
    [RequestSizeLimit(MaxFileSizeBytes)]
    public async Task<IActionResult> Upload(IFormFile file)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { error = "Файл не передан или пустой" });

        if (!file.FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { error = "Принимаются только PDF-файлы" });

        if (file.Length > MaxFileSizeBytes)
            return BadRequest(new { error = "Файл превышает допустимый размер 50 МБ" });

        var documentId = Guid.NewGuid();

        // 1. Сохраняем файл на диск
        var (filePath, fileSize) = await storage.SaveAsync(file, documentId);

        // 2. Записываем метаданные в БД
        var document = await repository.CreateAsync(new PdfDocument
        {
            Id       = documentId,
            FileName = file.FileName,
            FilePath = filePath,
            FileSize = fileSize,
            Status   = ProcessingStatus.Pending
        });

        // 3. Публикуем задачу в RabbitMQ
        publisher.Publish(new ProcessingMessage
        {
            DocumentId = document.Id,
            FilePath   = filePath,
            FileName   = file.FileName
        });

        logger.LogInformation(
            "Документ {DocumentId} ({FileName}) принят и поставлен в очередь",
            document.Id, file.FileName);

        return CreatedAtAction(nameof(GetText), new { id = document.Id }, new PdfDocumentDto
        {
            Id        = document.Id,
            FileName  = document.FileName,
            FileSize  = document.FileSize,
            Status    = document.Status.ToString(),
            CreatedAt = document.CreatedAt,
            UpdatedAt = document.UpdatedAt
        });
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var documents = await repository.GetAllAsync();
        return Ok(documents);
    }

    [HttpGet("{id:guid}/text")]
    public async Task<IActionResult> GetText(Guid id)
    {
        var document = await repository.GetByIdAsync(id);

        if (document is null)
            return NotFound(new { error = $"Документ {id} не найден" });

        var result = new PdfContentDto
        {
            DocumentId = document.Id,
            FileName   = document.FileName,
            Status     = document.Status.ToString()
        };

        if (document.Status == ProcessingStatus.Completed)
        {
            var content    = await repository.GetContentAsync(id);
            result.Text      = content?.Text;
            result.PageCount = content?.PageCount;
        }
        else if (document.Status == ProcessingStatus.Failed)
        {
            result.Text = document.Error;
        }

        return Ok(result);
    }
}