namespace ApiGateway.Services;

public class FileStorageService(IConfiguration configuration, ILogger<FileStorageService> logger) : IFileStorageService
{
    private readonly string _uploadPath = configuration["Storage:UploadPath"]
        ?? throw new InvalidOperationException("Storage:UploadPath не задан в конфигурации");

    public async Task<(string filePath, long fileSize)> SaveAsync(IFormFile file, Guid documentId)
    {
        Directory.CreateDirectory(_uploadPath);

        var fileName = $"{documentId}.pdf";
        var filePath = Path.Combine(_uploadPath, fileName);

        await using var stream = File.Create(filePath);
        await file.CopyToAsync(stream);

        logger.LogInformation(
            "Файл '{OriginalName}' сохранён по пути {FilePath}",
            file.FileName, filePath);

        return (filePath, file.Length);
    }
}