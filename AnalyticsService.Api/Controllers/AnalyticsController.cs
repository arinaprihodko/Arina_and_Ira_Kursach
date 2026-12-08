using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AnalyticsService.Api.Infrastructure.Persistence;

namespace AnalyticsService.Api.Controllers;

[ApiController]
[Route("api/analytics")]
public class AnalyticsController : ControllerBase
{
    private readonly AnalyticsDbContext _db;

    public AnalyticsController(AnalyticsDbContext db) => _db = db;

    [HttpGet("{productId}")]
    public async Task<IActionResult> GetStat(Guid productId)
    {
        var stat = await _db.ProductStatistics.FirstOrDefaultAsync(s => s.Id == productId);
        if (stat == null) return NotFound();
        return Ok(new { ProductId = stat.Id, AverageRating = stat.AverageRating, TotalReviews = stat.TotalReviews });
    }
}