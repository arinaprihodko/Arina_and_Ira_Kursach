namespace ReviewService.Api.Domain.Entities;

public class ReviewModerationLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ReviewId { get; set; }
    public Review Review { get; set; } = null!;
    public Guid ModeratorId { get; set; }
    public string Action { get; set; } = null!; // Approve, Reject
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}