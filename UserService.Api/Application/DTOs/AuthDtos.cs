using System.ComponentModel.DataAnnotations;

namespace UserService.Api.Application.DTOs;

public record RegisterRequest(
    [Required(ErrorMessage = "Email обязателен")]
    [EmailAddress(ErrorMessage = "Некорректный формат Email")]
    string Email,

    [Required(ErrorMessage = "Пароль обязателен")]
    [MinLength(6, ErrorMessage = "Пароль должен быть не менее 6 символов")]
    string Password,

    [Required(ErrorMessage = "Имя обязательно")]
    [StringLength(100, ErrorMessage = "Имя не должно превышать 100 символов")]
    string FullName
);

public record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password
);

public record RefreshRequest(
    [Required] string RefreshToken
);

public record AuthResponse(string AccessToken, string RefreshToken, DateTime AccessTokenExpiresAt);

public record UserProfileResponse(Guid Id, string Email, string FullName, string? Phone, string[] Roles);

public record UpdateProfileRequest(
    [Required, StringLength(100)] string FullName,
    [Phone(ErrorMessage = "Некорректный формат телефона")] string? Phone
);

public record AddAddressRequest(
    [Required, StringLength(255)] string City,
    [Required, StringLength(255)] string Street,
    [Required, StringLength(255)] string Building,
    [StringLength(255)] string? Apartment,
    bool IsDefault
);

public record AddressResponse(
    Guid Id,
    string City,
    string Street,
    string Building,
    string? Apartment,
    bool IsDefault
);