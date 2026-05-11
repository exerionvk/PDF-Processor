using System.Text;
using System.Text.Json;
using ApiGateway.Models;
using RabbitMQ.Client;

namespace ApiGateway.Services;

public class RabbitMqPublisher : IRabbitMqPublisher, IDisposable
{
    private readonly IConnection _connection;
    private readonly IModel _channel;
    private readonly string _queueName;
    private readonly ILogger<RabbitMqPublisher> _logger;

    public RabbitMqPublisher(IConfiguration configuration, ILogger<RabbitMqPublisher> logger)
    {
        _logger = logger;
        _queueName = configuration["RabbitMq:QueueName"]
            ?? throw new InvalidOperationException("RabbitMq:QueueName не задан в конфигурации");

        var factory = new ConnectionFactory
        {
            HostName               = configuration["RabbitMq:Host"] ?? "localhost",
            Port                   = int.Parse(configuration["RabbitMq:Port"] ?? "5672"),
            UserName               = configuration["RabbitMq:Username"] ?? "guest",
            Password               = configuration["RabbitMq:Password"] ?? "guest",
            AutomaticRecoveryEnabled  = true,
            NetworkRecoveryInterval   = TimeSpan.FromSeconds(10)
        };

        _connection = factory.CreateConnection("api-gateway");
        _channel    = _connection.CreateModel();
        _channel.QueueDeclare(
            queue:      _queueName,
            durable:    true,
            exclusive:  false,
            autoDelete: false,
            arguments:  null);

        _logger.LogInformation("RabbitMQ: подключение установлено, очередь '{Queue}'", _queueName);
    }

    public void Publish(ProcessingMessage message)
    {
        var body  = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message));
        var props = _channel.CreateBasicProperties();

        props.Persistent   = true;
        props.ContentType  = "application/json";
        props.MessageId    = message.DocumentId.ToString();

        _channel.BasicPublish(
            exchange:         string.Empty,
            routingKey:       _queueName,
            basicProperties:  props,
            body:             body);

        _logger.LogInformation(
            "Сообщение для документа {DocumentId} отправлено в очередь", message.DocumentId);
    }

    public void Dispose()
    {
        _channel.Close();
        _connection.Close();
    }
}