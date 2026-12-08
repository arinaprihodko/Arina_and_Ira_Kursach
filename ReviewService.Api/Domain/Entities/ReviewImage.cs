namespace ReviewService.Api.Domain.Entities;

public class ReviewImage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ReviewId { get; set; }
    public Review Review { get; set; } = null!;
    public string ImageUrl { get; set; } = null!;
    public int SortOrder { get; set; }
}