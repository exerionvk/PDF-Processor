using ApiGateway.Models;
using ApiGateway.Services;
using Microsoft.AspNetCore.Mvc;

namespace ApiGateway.Controllers;

[ApiController]
[Route("api/pdfs")]
public class PdfsController(
    IPdfRepository repository,
    IFileStorageService storage) : ControllerBase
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
        var (filePath, fileSize) = await storage.SaveAsync(file, documentId);

        var document = await repository.CreateAsync(new PdfDocument
        {
            Id       = documentId,
            FileName = file.FileName,
            FilePath = filePath,
            FileSize = fileSize
        });

        return CreatedAtAction(nameof(GetText), new { id = document.Id }, new PdfDocumentDto
        {
            Id        = document.Id,
            FileName  = document.FileName,
            FileSize  = document.FileSize,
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
            FileName   = document.FileName
        };

        return Ok(result);
    }
}