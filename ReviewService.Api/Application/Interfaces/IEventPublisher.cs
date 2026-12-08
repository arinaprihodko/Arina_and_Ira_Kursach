namespace ReviewService.Api.Application.Interfaces;

public interface IEventPublisher
{
    Task PublishReviewCreatedAsync(Guid reviewId, Guid productId, Guid userId, byte rating);
}