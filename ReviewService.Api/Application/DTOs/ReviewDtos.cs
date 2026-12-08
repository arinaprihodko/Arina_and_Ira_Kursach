using System.ComponentModel.DataAnnotations;

namespace ReviewService.Api.Application.DTOs;

public record CreateReviewRequest(
    [Required(ErrorMessage = "ID товара обязателен")]
    Guid ProductId,

    [Required(ErrorMessage = "Рейтинг обязателен")]
    [Range(1, 5, ErrorMessage = "Рейтинг должен быть от 1 до 5")]
    byte Rating,

    [StringLength(2000, ErrorMessage = "Комментарий не должен превышать 2000 символов")]
    string? Comment
);

public record RejectReviewRequest(
    [Required(ErrorMessage = "Причина отклонения обязательна")]
    [StringLength(500, ErrorMessage = "Причина не должна превышать 500 символов")]
    string Reason
);

public record ReviewDto(
    Guid Id,
    Guid ProductId,
    Guid UserId,
    byte Rating,
    string? Comment,
    string Status,
    DateTime CreatedAt
);

public record PagedResult<T>(IEnumerable<T> Items, int TotalCount, int Page, int Size);