using Dapper;
using Npgsql;

namespace BackgroundWorker.Services;

public class PdfRepository(IConfiguration configuration, ILogger<PdfRepository> logger)
{
    private NpgsqlConnection CreateConnection() =>
        new(configuration.GetConnectionString("Postgres"));

    public async Task SetStatusProcessingAsync(Guid documentId)
    {
        const string sql = """
            UPDATE documents
            SET status = 'Processing'::processing_status
            WHERE id = @documentId
            """;

        await using var conn = CreateConnection();
        await conn.ExecuteAsync(sql, new { documentId });

        logger.LogInformation("Документ {DocumentId} → статус: Processing", documentId);
    }

    public async Task SaveResultAsync(Guid documentId, string text, int pageCount)
    {
        await using var conn = CreateConnection();
        await conn.OpenAsync();
        await using var tx = await conn.BeginTransactionAsync();

        try
        {
            await conn.ExecuteAsync("""
                UPDATE documents
                SET status = 'Completed'::processing_status
                WHERE id = @documentId
                """, new { documentId }, tx);

            await conn.ExecuteAsync("""
                INSERT INTO document_contents (document_id, text, page_count)
                VALUES (@documentId, @text, @pageCount)
                ON CONFLICT (document_id) DO UPDATE
                    SET text       = EXCLUDED.text,
                        page_count = EXCLUDED.page_count
                """, new { documentId, text, pageCount }, tx);

            await tx.CommitAsync();

            logger.LogInformation(
                "Документ {DocumentId} → статус: Completed ({PageCount} стр.)",
                documentId, pageCount);
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task SetStatusFailedAsync(Guid documentId, string error)
    {
        const string sql = """
            UPDATE documents
            SET status = 'Failed'::processing_status,
                error  = @error
            WHERE id = @documentId
            """;

        await using var conn = CreateConnection();
        await conn.ExecuteAsync(sql, new { documentId, error });

        logger.LogWarning(
            "Документ {DocumentId} → статус: Failed. Причина: {Error}",
            documentId, error);
    }
}