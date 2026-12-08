using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Microsoft.EntityFrameworkCore;
using AnalyticsService.Api.Domain.Entities;
using AnalyticsService.Api.Infrastructure.Persistence;

namespace AnalyticsService.Api.Infrastructure.Services;

public class ReviewConsumer : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IConfiguration _config;
    private readonly ILogger<ReviewConsumer> _logger;
    private IConnection? _connection;
    private IChannel? _channel;

    public ReviewConsumer(IServiceProvider serviceProvider, IConfiguration config, ILogger<ReviewConsumer> logger)
    {
        _serviceProvider = serviceProvider;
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

        _logger.LogInformation("Analytics Consumer started. Waiting for messages...");
        await base.StartAsync(cancellationToken);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var consumer = new AsyncEventingBasicConsumer(_channel!);
        consumer.ReceivedAsync += async (model, ea) =>
        {
            var body = ea.Body.ToArray();
            var message = Encoding.UTF8.GetString(body);
            _logger.LogInformation("Received message: {Message}", message);

            try
            {
                var reviewData = JsonSerializer.Deserialize<ReviewCreatedEvent>(message);
                if (reviewData != null)
                {
                    await UpdateStatisticsAsync(reviewData);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing message");
            }

            await _channel!.BasicAckAsync(ea.DeliveryTag, false);
        };

        await _channel!.BasicConsumeAsync(queue: "review_created_queue", autoAck: false, consumer: consumer);
        await Task.CompletedTask;
    }

    private async Task UpdateStatisticsAsync(ReviewCreatedEvent data)
    {
        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AnalyticsDbContext>();

        // Ищем статистику по товару
        var stat = await db.ProductStatistics.FirstOrDefaultAsync(s => s.Id == data.ProductId);

        if (stat == null)
        {
            // Если нет, создаем новую
            stat = new ProductStatistic
            {
                Id = data.ProductId,
                AverageRating = data.Rating,
                TotalReviews = 1,
                LastUpdatedAt = DateTime.UtcNow
            };
            db.ProductStatistics.Add(stat);
        }
        else
        {
            // Если есть, пересчитываем средний рейтинг
            var newTotal = stat.TotalReviews + 1;
            stat.AverageRating = (stat.AverageRating * stat.TotalReviews + data.Rating) / newTotal;
            stat.TotalReviews = newTotal;
            stat.LastUpdatedAt = DateTime.UtcNow;
        }

        await db.SaveChangesAsync();
        _logger.LogInformation("Statistics updated for Product {ProductId}: Avg={Avg}, Total={Total}",
            data.ProductId, stat.AverageRating, stat.TotalReviews);
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await _channel?.CloseAsync()!;
        await _connection?.CloseAsync()!;
        await base.StopAsync(cancellationToken);
    }
}

public class ReviewCreatedEvent
{
    public Guid ReviewId { get; set; }
    public Guid ProductId { get; set; }
    public Guid UserId { get; set; }
    public byte Rating { get; set; }
    public DateTime CreatedAt { get; set; }
}