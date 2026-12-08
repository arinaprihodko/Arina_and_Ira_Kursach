using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ReviewService.Api.Application.DTOs;
using ReviewService.Api.Application.Interfaces;
using ReviewService.Api.Domain.Entities;
using ReviewService.Api.Infrastructure.Persistence;
using System.Security.Claims;

namespace ReviewService.Api.Controllers;

[ApiController]
[Route("api/reviews")]
[Authorize]
public class ReviewsController : ControllerBase
{
    private readonly ReviewDbContext _db;
    private readonly IEventPublisher _publisher;
    private readonly IProductValidator _productValidator; 
    private readonly ILogger<ReviewsController> _logger;
    
    public ReviewsController(
        ReviewDbContext db,
        IEventPublisher publisher,
        IProductValidator productValidator, 
        ILogger<ReviewsController> logger)
    {
        _db = db;
        _publisher = publisher;
        _productValidator = productValidator;
        _logger = logger;
    }

    [HttpPost]
    public async Task<ActionResult> Create([FromBody] CreateReviewRequest request)
    {
        if (request.Rating < 1 || request.Rating > 5)
            return BadRequest(new { message = "Оценка должна быть от 1 до 5" });

        // ПРОВЕРКА СУЩЕСТВОВАНИЯ ТОВАРА
        var productExists = await _productValidator.ProductExistsAsync(request.ProductId);
        if (!productExists)
            return NotFound(new { message = "Товар не найден или снят с публикации" });

        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(userIdStr, out var userId))
            return Unauthorized();

        var review = new Review
        {
            ProductId = request.ProductId,
            UserId = userId,
            Rating = request.Rating,
            Comment = request.Comment,
            Status = "Pending"
        };

        try
        {
            _db.Reviews.Add(review);
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException?.Message.Contains("UQ_Reviews_User_Product") == true)
        {
            return Conflict(new { message = "Вы уже оставляли отзыв на этот товар" });
        }

        await _publisher.PublishReviewCreatedAsync(review.Id, review.ProductId, review.UserId, review.Rating);

        _logger.LogInformation("Review created: {ReviewId}", review.Id);
        return CreatedAtAction(nameof(Create), new { id = review.Id });
    }

    [HttpPost("{reviewId}/images")]
    [Authorize]
    public async Task<IActionResult> UploadReviewImage(Guid reviewId, IFormFile uploadedFile)
    {
        if (reviewId == Guid.Empty)
            return BadRequest(new { message = "Некорректный идентификатор отзыва" });

        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(userIdStr, out var userId))
            return Unauthorized();

        var review = await _db.Reviews.FirstOrDefaultAsync(r => r.Id == reviewId && r.UserId == userId);
        if (review == null)
            return NotFound(new { message = "Отзыв не найден или не принадлежит вам" });

        if (uploadedFile == null || uploadedFile.Length == 0)
            return BadRequest(new { message = "Файл пуст" });

        if (uploadedFile.Length > 5 * 1024 * 1024)
            return BadRequest(new { message = "Размер файла превышает 5MB" });

        var allowedMimeTypes = new[] { "image/jpeg", "image/png", "image/gif", "image/webp" };
        if (!allowedMimeTypes.Contains(uploadedFile.ContentType.ToLower()))
            return BadRequest(new { message = "Недопустимый тип файла. Разрешены только изображения (JPEG, PNG, GIF, WEBP)" });

        using var memoryStream = new MemoryStream();
        await uploadedFile.CopyToAsync(memoryStream);
        var fileBytes = memoryStream.ToArray();

        if (!IsImage(fileBytes))
            return BadRequest(new { message = "Файл не является валидным изображением" });

        var fileName = $"{Guid.NewGuid()}{Path.GetExtension(uploadedFile.FileName)}";
        var folderPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images");

        if (!Directory.Exists(folderPath))
            Directory.CreateDirectory(folderPath);

        var filePath = Path.Combine(folderPath, fileName);
        await System.IO.File.WriteAllBytesAsync(filePath, fileBytes);

        var reviewImage = new ReviewImage
        {
            ReviewId = reviewId,
            ImageUrl = $"/images/{fileName}",
            SortOrder = 0
        };

        _db.ReviewImages.Add(reviewImage);
        await _db.SaveChangesAsync();

        _logger.LogInformation("Image uploaded for review {ReviewId}", reviewId);
        return Ok(new { message = "Картинка загружена", url = reviewImage.ImageUrl });
    }

    private bool IsImage(byte[] bytes)
    {
        if (bytes.Length < 4) return false;

        if (bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF) return true; // JPEG
        if (bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47) return true; // PNG
        if (bytes[0] == 0x47 && bytes[1] == 0x49 && bytes[2] == 0x46 && bytes[3] == 0x38) return true; // GIF

        if (bytes.Length > 12 && bytes[0] == 0x52 && bytes[1] == 0x49 && bytes[2] == 0x46 && bytes[3] == 0x46 &&
            bytes[8] == 0x57 && bytes[9] == 0x45 && bytes[10] == 0x42 && bytes[11] == 0x50) return true; // WEBP

        return false;
    }

    [HttpGet("product/{productId}")]
    [AllowAnonymous]
    public async Task<ActionResult<PagedResult<ReviewDto>>> GetProductReviews(
        Guid productId,
        [FromQuery] int page = 1,
        [FromQuery] int size = 10)
    {
        if (productId == Guid.Empty)
            return BadRequest(new { message = "Некорректный идентификатор товара" });

        if (page < 1) page = 1;
        if (size < 1 || size > 50) size = 10;

        var query = _db.Reviews
            .Where(r => r.ProductId == productId && r.Status == "Approved");

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * size)
            .Take(size)
            .Select(r => new ReviewDto(r.Id, r.ProductId, r.UserId, r.Rating, r.Comment, r.Status, r.CreatedAt))
            .ToListAsync();

        return Ok(new PagedResult<ReviewDto>(items, totalCount, page, size));
    }

    [HttpGet("pending")]
    [Authorize(Roles = "Admin,Moderator")]
    public async Task<ActionResult<PagedResult<ReviewDto>>> GetPendingReviews(
        [FromQuery] int page = 1,
        [FromQuery] int size = 10)
    {
        if (page < 1) page = 1;
        if (size < 1 || size > 50) size = 10;

        var query = _db.Reviews.Where(r => r.Status == "Pending");

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderBy(r => r.CreatedAt)
            .Skip((page - 1) * size)
            .Take(size)
            .Select(r => new ReviewDto(r.Id, r.ProductId, r.UserId, r.Rating, r.Comment, r.Status, r.CreatedAt))
            .ToListAsync();

        return Ok(new PagedResult<ReviewDto>(items, totalCount, page, size));
    }

    [HttpPost("{id}/approve")]
    [Authorize(Roles = "Admin,Moderator")]
    public async Task<IActionResult> ApproveReview(Guid id)
    {
        if (id == Guid.Empty)
            return BadRequest(new { message = "Некорректный идентификатор отзыва" });

        var review = await _db.Reviews.FindAsync(id);
        if (review == null) return NotFound(new { message = "Отзыв не найден" });

        var moderatorIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(moderatorIdStr, out var moderatorId))
            return Unauthorized();

        review.Status = "Approved";
        review.UpdatedAt = DateTime.UtcNow;

        _db.ReviewModerationLogs.Add(new ReviewModerationLog
        {
            ReviewId = review.Id,
            ModeratorId = moderatorId,
            Action = "Approve",
            Comment = "Отзыв одобрен",
            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        _logger.LogInformation("Отзыв {ReviewId} одобрен модератором {ModeratorId}", id, moderatorId);

        return Ok(new { message = "Отзыв одобрен" });
    }

    [HttpPost("{id}/reject")]
    [Authorize(Roles = "Admin,Moderator")]
    public async Task<IActionResult> RejectReview(Guid id, [FromBody] RejectReviewRequest request)
    {
        if (id == Guid.Empty)
            return BadRequest(new { message = "Некорректный идентификатор отзыва" });

        if (string.IsNullOrWhiteSpace(request.Reason))
            return BadRequest(new { message = "Необходимо указать причину отклонения" });

        var review = await _db.Reviews.FindAsync(id);
        if (review == null) return NotFound(new { message = "Отзыв не найден" });

        var moderatorIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(moderatorIdStr, out var moderatorId))
            return Unauthorized();

        review.Status = "Rejected";
        review.RejectionReason = request.Reason;
        review.UpdatedAt = DateTime.UtcNow;

        _db.ReviewModerationLogs.Add(new ReviewModerationLog
        {
            ReviewId = review.Id,
            ModeratorId = moderatorId,
            Action = "Reject",
            Comment = request.Reason,
            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        _logger.LogInformation("Отзыв {ReviewId} отклонен модератором {ModeratorId}. Причина: {Reason}", id, moderatorId, request.Reason);

        return Ok(new { message = "Отзыв отклонен" });
    }
}