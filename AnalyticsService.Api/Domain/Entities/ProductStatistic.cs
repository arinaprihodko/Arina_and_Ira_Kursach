namespace AnalyticsService.Api.Domain.Entities;

public class ProductStatistic
{
    public Guid Id { get; set; } // Это ProductId
    public decimal AverageRating { get; set; }
    public int TotalReviews { get; set; }
    public DateTime LastUpdatedAt { get; set; } = DateTime.UtcNow;
}