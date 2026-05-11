using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace BackgroundWorker.Services;

public class RabbitMqConsumer : IDisposable
{
    private readonly IConnection _connection;
    private readonly IModel _channel;
    private readonly string _queueName;
    private readonly ILogger<RabbitMqConsumer> _logger;

    public RabbitMqConsumer(IConfiguration configuration, ILogger<RabbitMqConsumer> logger)
    {
        _logger = logger;
        _queueName = configuration["RabbitMq:QueueName"]
            ?? throw new InvalidOperationException("RabbitMq:QueueName не задан в конфигурации");

        var factory = new ConnectionFactory
        {
            HostName                 = configuration["RabbitMq:Host"] ?? "localhost",
            Port                     = int.Parse(configuration["RabbitMq:Port"] ?? "5672"),
            UserName                 = configuration["RabbitMq:Username"] ?? "guest",
            Password                 = configuration["RabbitMq:Password"] ?? "guest",
            AutomaticRecoveryEnabled = true,
            NetworkRecoveryInterval  = TimeSpan.FromSeconds(10),
            DispatchConsumersAsync   = true
        };

        _connection = factory.CreateConnection("pdf-worker");
        _channel = _connection.CreateModel();
        _channel.QueueDeclare(
            queue:      _queueName,
            durable:    true,
            exclusive:  false,
            autoDelete: false,
            arguments:  null);

        _channel.BasicQos(prefetchSize: 0, prefetchCount: 1, global: false);

        _logger.LogInformation("RabbitMQ: подключение установлено, очередь '{Queue}'", _queueName);
    }

    public void StartConsuming(AsyncEventHandler<BasicDeliverEventArgs> handler)
    {
        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.Received += handler;

        _channel.BasicConsume(
            queue:    _queueName,
            autoAck:  false,
            consumer: consumer);
    }

    public void Ack(ulong deliveryTag) =>
        _channel.BasicAck(deliveryTag, multiple: false);

    public void Reject(ulong deliveryTag) =>
        _channel.BasicReject(deliveryTag, requeue: false);

    public void Dispose()
    {
        _channel.Close();
        _connection.Close();
    }
}