using BackgroundWorker.Models;
using BackgroundWorker.Services;
using RabbitMQ.Client.Events;
using System.Text;
using System.Text.Json;

namespace BackgroundWorker;

public class PdfProcessingWorker(
    RabbitMqConsumer consumer,
    PdfRepository repository,
    IPdfTextExtractor extractor,
    ILogger<PdfProcessingWorker> logger) : BackgroundService
{
    private readonly RabbitMqConsumer _consumer = consumer;
    private readonly PdfRepository _repository = repository;
    private readonly IPdfTextExtractor _extractor = extractor;
    private readonly ILogger<PdfProcessingWorker> _logger = logger;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);

        _consumer.StartConsuming(ProcessMessageAsync);

        _logger.LogInformation("Воркер запущен");

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private async Task ProcessMessageAsync(object sender, BasicDeliverEventArgs ea)
    {
        ProcessingMessage? message = null;

        try
        {
            var json = Encoding.UTF8.GetString(ea.Body.ToArray());
            message = JsonSerializer.Deserialize<ProcessingMessage>(json);

            if (message is null)
            {
                _logger.LogWarning("Получено пустое или некорректное сообщение — отклоняем");
                _consumer.Reject(ea.DeliveryTag);
                return;
            }

            _logger.LogInformation(
                "Получено сообщение: документ {DocumentId} ({FileName})",
                message.DocumentId, message.FileName);

            // Шаг 1: помечаем документ как "в обработке"
            await _repository.SetStatusProcessingAsync(message.DocumentId);

            // Шаг 2: извлекаем текст из PDF
            var (text, pageCount) = _extractor.Extract(message.FilePath);

            // Шаг 3: сохраняем результат и меняем статус на Completed (атомарно)
            await _repository.SaveResultAsync(message.DocumentId, text, pageCount);

            // Шаг 4: подтверждаем сообщение — удаляется из очереди
            _consumer.Ack(ea.DeliveryTag);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Ошибка при обработке документа {DocumentId}",
                message?.DocumentId.ToString() ?? "неизвестен");

            if (message is not null)
            {
                try
                {
                    await _repository.SetStatusFailedAsync(message.DocumentId, ex.Message);
                }
                catch (Exception dbEx)
                {
                    _logger.LogError(dbEx,
                        "Не удалось обновить статус ошибки для документа {DocumentId}",
                        message.DocumentId);
                }
            }
            _consumer.Reject(ea.DeliveryTag);
        }
    }

    public override void Dispose()
    {
        _consumer.Dispose();
        base.Dispose();
    }
}