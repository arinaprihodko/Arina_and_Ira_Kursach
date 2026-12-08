using Microsoft.EntityFrameworkCore;
using AnalyticsService.Api.Domain.Entities;

namespace AnalyticsService.Api.Infrastructure.Persistence;

public class AnalyticsDbContext : DbContext
{
    public AnalyticsDbContext(DbContextOptions<AnalyticsDbContext> options) : base(options) { }

    public DbSet<ProductStatistic> ProductStatistics => Set<ProductStatistic>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ProductStatistic>(entity =>
        {
            // Точное имя таблицы из твоего SQL-скрипта
            entity.ToTable("ProductStatistics");

            entity.HasKey(e => e.Id);

            // Точные имена колонок из твоего SQL-скрипта
            entity.Property(e => e.Id).HasColumnName("Id_Product");
            entity.Property(e => e.AverageRating).HasColumnName("Average_Rating").HasColumnType("decimal(3,2)");
            entity.Property(e => e.TotalReviews).HasColumnName("Total_Reviews");
            entity.Property(e => e.LastUpdatedAt).HasColumnName("Last_Updated_At");
        });
    }
}