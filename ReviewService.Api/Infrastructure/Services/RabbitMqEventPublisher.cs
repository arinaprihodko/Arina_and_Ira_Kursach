using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using ReviewService.Api.Application.Interfaces;

namespace ReviewService.Api.Infrastructure.Services;

public class RabbitMqEventPublisher : IEventPublisher
{
    private readonly IConfiguration _config;
    private readonly ILogger<RabbitMqEventPublisher> _logger;

    public RabbitMqEventPublisher(IConfiguration config, ILogger<RabbitMqEventPublisher> logger)
    {
        _config = config;
        _logger = logger;
    }

    public Task PublishReviewCreatedAsync(Guid reviewId, Guid productId, Guid userId, byte rating)
    {
        var factory = new ConnectionFactory
        {
            HostName = _config["RabbitMQ:Host"] ?? "localhost",
            UserName = _config["RabbitMQ:Username"] ?? "guest",
            Password = _config["RabbitMQ:Password"] ?? "guest"
        };

        // В новых версиях RabbitMQ.Client (7.x) используется IChannel вместо IModel
        using var connection = factory.CreateConnectionAsync().GetAwaiter().GetResult();
        using var channel = connection.CreateChannelAsync().GetAwaiter().GetResult();

        channel.QueueDeclareAsync(queue: "review_created_queue",
                             durable: true,
                             exclusive: false,
                             autoDelete: false,
                             arguments: null).GetAwaiter().GetResult();

        var message = new { ReviewId = reviewId, ProductId = productId, UserId = userId, Rating = rating, CreatedAt = DateTime.UtcNow };
        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message));

        channel.BasicPublishAsync(exchange: "", routingKey: "review_created_queue", body: body).GetAwaiter().GetResult();

        _logger.LogInformation("Event ReviewCreated published for ReviewId: {ReviewId}", reviewId);
        return Task.CompletedTask;
    }
}