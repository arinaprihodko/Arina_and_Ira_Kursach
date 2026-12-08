using System.Text;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace NotificationService.Api.Infrastructure.Services;

public class NotificationConsumer : BackgroundService
{
    private readonly IConfiguration _config;
    private readonly ILogger<NotificationConsumer> _logger;
    private IConnection? _connection;
    private IChannel? _channel;

    public NotificationConsumer(IConfiguration config, ILogger<NotificationConsumer> logger)
    {
        _config = config;
        _logger = logger;
    }

    public override async Task StartAsync(CancellationToken cancellationToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _config["RabbitMQ:Host"] ?? "localhost",
            UserName = _config["RabbitMQ:Username"] ?? "guest",
            Password = _config["RabbitMQ:Password"] ?? "guest"
        };

        _connection = await factory.CreateConnectionAsync(cancellationToken);
        _channel = await _connection.CreateChannelAsync(options: null, cancellationToken: cancellationToken);

        await _channel.QueueDeclareAsync(queue: "review_created_queue",
            durable: true, exclusive: false, autoDelete: false, arguments: null,
            cancellationToken: cancellationToken);

        _logger.LogInformation("Notification Consumer started. Waiting for messages...");
        await base.StartAsync(cancellationToken);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var consumer = new AsyncEventingBasicConsumer(_channel!);
        consumer.ReceivedAsync += async (model, ea) =>
        {
            var body = ea.Body.ToArray();
            var message = Encoding.UTF8.GetString(body);

            // Имитация отправки email (в реальности здесь был бы SMTP-клиент)
            _logger.LogInformation("Отправка уведомления по email о новом отзыве: {Message}", message);

            await _channel!.BasicAckAsync(ea.DeliveryTag, false);
        };

        await _channel!.BasicConsumeAsync(queue: "review_created_queue", autoAck: false, consumer: consumer);
        await Task.CompletedTask;
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await _channel?.CloseAsync()!;
        await _connection?.CloseAsync()!;
        await base.StopAsync(cancellationToken);
    }
}