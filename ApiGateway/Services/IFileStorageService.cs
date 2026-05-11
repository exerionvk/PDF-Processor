namespace ApiGateway.Services;

public interface IFileStorageService
{
    Task<(string filePath, long fileSize)> SaveAsync(IFormFile file, Guid documentId);
}