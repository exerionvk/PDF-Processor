using ApiGateway.Models;

namespace ApiGateway.Services;

public interface IPdfRepository
{
    Task<PdfDocument> CreateAsync(PdfDocument document);
    Task<IEnumerable<PdfDocumentDto>> GetAllAsync();
    Task<PdfDocument?> GetByIdAsync(Guid id);
    Task<PdfContent?> GetContentAsync(Guid documentId);
}