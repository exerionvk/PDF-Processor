using ApiGateway.Models;
using Dapper;
using Npgsql;

namespace ApiGateway.Services;

public class PdfRepository(IConfiguration configuration, ILogger<PdfRepository> logger) : IPdfRepository
{
    private NpgsqlConnection CreateConnection() =>
        new(configuration.GetConnectionString("Postgres"));

    public async Task<PdfDocument> CreateAsync(PdfDocument document)
    {
        const string sql = """
            INSERT INTO documents (id, file_name, file_path, file_size, status)
            VALUES (@Id, @FileName, @FilePath, @FileSize, @Status::processing_status)
            RETURNING *
            """;

        await using var conn = CreateConnection();
        var row = await conn.QuerySingleAsync(sql, new
        {
            document.Id,
            document.FileName,
            document.FilePath,
            document.FileSize,
            Status = document.Status.ToString()
        });

        var result = MapDocument(row);

        logger.LogInformation("Документ {DocumentId} сохранён в БД", (object)result.Id);

        return result;
    }

    public async Task<IEnumerable<PdfDocumentDto>> GetAllAsync()
    {
        const string sql = """
            SELECT id, file_name, file_size, status, error, created_at, updated_at
            FROM documents
            ORDER BY created_at DESC
            """;

        await using var conn = CreateConnection();
        var rows = await conn.QueryAsync(sql);

        return rows.Select(r => new PdfDocumentDto
        {
            Id        = r.id,
            FileName  = r.file_name,
            FileSize  = r.file_size,
            Status    = r.status,
            Error     = r.error,
            CreatedAt = r.created_at,
            UpdatedAt = r.updated_at
        });
    }

    public async Task<PdfDocument?> GetByIdAsync(Guid id)
    {
        const string sql = "SELECT * FROM documents WHERE id = @id";

        await using var conn = CreateConnection();
        var row = await conn.QuerySingleOrDefaultAsync(sql, new { id });

        return row is null ? null : MapDocument(row);
    }

    public async Task<PdfContent?> GetContentAsync(Guid documentId)
    {
        const string sql = """
            SELECT id, document_id, text, page_count, created_at
            FROM document_contents
            WHERE document_id = @documentId
            """;

        await using var conn = CreateConnection();
        var row = await conn.QuerySingleOrDefaultAsync(sql, new { documentId });

        if (row is null) return null;

        return new PdfContent
        {
            Id         = row.id,
            DocumentId = row.document_id,
            Text       = row.text,
            PageCount  = row.page_count,
            CreatedAt  = row.created_at
        };
    }

    private static PdfDocument MapDocument(dynamic r) => new()
    {
        Id        = r.id,
        FileName  = r.file_name,
        FilePath  = r.file_path,
        FileSize  = r.file_size,
        Status    = Enum.Parse<ProcessingStatus>((string)r.status),
        Error     = r.error,
        CreatedAt = r.created_at,
        UpdatedAt = r.updated_at
    };
}