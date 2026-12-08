namespace ReviewService.Api.Domain.Entities;

public class ReviewReport
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ReviewId { get; set; }
    public Review Review { get; set; } = null!;
    public Guid ReporterId { get; set; }
    public string Status { get; set; } = "Open";
    public string Reason { get; set; } = null!;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}