using Microsoft.EntityFrameworkCore;
using ReviewService.Api.Domain.Entities;

namespace ReviewService.Api.Infrastructure.Persistence;

public class ReviewDbContext : DbContext
{
    public ReviewDbContext(DbContextOptions<ReviewDbContext> options) : base(options) { }

    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<ReviewImage> ReviewImages => Set<ReviewImage>();
    public DbSet<ReviewVote> ReviewVotes => Set<ReviewVote>();
    public DbSet<ReviewReport> ReviewReports => Set<ReviewReport>();
    public DbSet<ReviewModerationLog> ReviewModerationLogs => Set<ReviewModerationLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // REVIEWS_KURSACH
        modelBuilder.Entity<Review>(entity =>
        {
            entity.ToTable("Reviews_Kursach");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("Id_Reviews");
            entity.Property(e => e.ProductId).HasColumnName("Product_Id");
            entity.Property(e => e.UserId).HasColumnName("Users_Id");
            entity.Property(e => e.Rating).HasColumnName("Rating");
            entity.Property(e => e.Comment).HasColumnName("Comment");
            entity.Property(e => e.Status).HasColumnName("Status");
            entity.Property(e => e.RejectionReason).HasColumnName("Rejection_Reason");
            entity.Property(e => e.CreatedAt).HasColumnName("Created_At");
            entity.Property(e => e.UpdatedAt).HasColumnName("Update_At");
        });

        // REVIEW_IMAGES
        modelBuilder.Entity<ReviewImage>(entity =>
        {
            entity.ToTable("Review_Images");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("Id_Review_Images");
            entity.Property(e => e.ReviewId).HasColumnName("Reviews_Id");
            entity.Property(e => e.ImageUrl).HasColumnName("Image_Url");
            entity.Property(e => e.SortOrder).HasColumnName("Sort_Order");
            entity.HasOne(e => e.Review).WithMany(r => r.Images).HasForeignKey(e => e.ReviewId).OnDelete(DeleteBehavior.Cascade);
        });

        // REVIEW_VOTES
        modelBuilder.Entity<ReviewVote>(entity =>
        {
            entity.ToTable("Review_Votes");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("Id_Review_Votes");
            entity.Property(e => e.ReviewId).HasColumnName("Reviews_Id");
            entity.Property(e => e.UserId).HasColumnName("Users_Id");
            entity.Property(e => e.IsHelpful).HasColumnName("Is_Helpful");
            entity.Property(e => e.CreatedAt).HasColumnName("Created_At");
            entity.HasOne(e => e.Review).WithMany(r => r.Votes).HasForeignKey(e => e.ReviewId).OnDelete(DeleteBehavior.Cascade);
        });

        // REVIEW_REPORTS
        modelBuilder.Entity<ReviewReport>(entity =>
        {
            entity.ToTable("Review_Reports");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("Id_Review_Reports");
            entity.Property(e => e.ReviewId).HasColumnName("Reviews_Id");
            entity.Property(e => e.ReporterId).HasColumnName("Reporter_Id");
            entity.Property(e => e.Status).HasColumnName("Status");
            entity.Property(e => e.Reason).HasColumnName("Reason");
            entity.Property(e => e.CreatedAt).HasColumnName("Created_At");
            entity.HasOne(e => e.Review).WithMany(r => r.Reports).HasForeignKey(e => e.ReviewId).OnDelete(DeleteBehavior.Cascade);
        });

        // REVIEW_MODERATION_LOGS
        modelBuilder.Entity<ReviewModerationLog>(entity =>
        {
            entity.ToTable("Review_Moderation_Logs");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("Id_Review_Moderation_Logs");
            entity.Property(e => e.ReviewId).HasColumnName("Reviews_Id");
            entity.Property(e => e.ModeratorId).HasColumnName("Moderator_Id");
            entity.Property(e => e.Action).HasColumnName("Action");
            entity.Property(e => e.Comment).HasColumnName("Comment");
            entity.Property(e => e.CreatedAt).HasColumnName("Created_At");
            entity.HasOne(e => e.Review).WithMany(r => r.ModerationLogs).HasForeignKey(e => e.ReviewId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}