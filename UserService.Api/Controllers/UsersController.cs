using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UserService.Api.Application.DTOs;
using UserService.Api.Domain.Entities;
using UserService.Api.Infrastructure.Persistence;

namespace UserService.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly UserDbContext _db;
    private readonly ILogger<UsersController> _logger;

    public UsersController(UserDbContext db, ILogger<UsersController> logger)
    {
        _db = db;
        _logger = logger;
    }

    [HttpGet("me")]
    public async Task<ActionResult<UserProfileResponse>> Me()
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
                     ?? User.FindFirstValue("sub")!);

        var user = await _db.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null) return NotFound();

        return Ok(new UserProfileResponse(
            user.Id, user.Email, user.FullName, user.Phone,
            user.UserRoles.Select(ur => ur.Role.Name).ToArray()));
    }

    [HttpPut("me")]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest request)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
                     ?? User.FindFirstValue("sub")!);

        var user = await _db.Users.FindAsync(userId);
        if (user == null) return NotFound();

        user.FullName = request.FullName;
        user.Phone = request.Phone;
        await _db.SaveChangesAsync();

        _logger.LogInformation("Profile updated: {UserId}", userId);
        return NoContent();
    }

    [HttpPost("me/avatar")]
    public async Task<IActionResult> UploadAvatar(IFormFile file)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { message = "Файл пуст" });

        // проверка размера (5 MB)
        if (file.Length > 5 * 1024 * 1024)
            return BadRequest(new { message = "Размер файла превышает ограничение в 5 МБ" });

        // проверка реального MIME-типа (содержимого)
        var allowedMimeTypes = new[] { "image/jpeg", "image/png", "image/gif", "image/webp" };
        if (!allowedMimeTypes.Contains(file.ContentType.ToLower()))
            return BadRequest(new { message = "Недопустимый тип файла. Разрешены только изображения" });

        // проверка "магических байтов"
        using var memoryStream = new MemoryStream();
        await file.CopyToAsync(memoryStream);
        var fileBytes = memoryStream.ToArray();

        if (!IsImage(fileBytes))
            return BadRequest(new { message = "Файл не является допустимым изображением" });

        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub")!);
        var user = await _db.Users.FindAsync(userId);
        if (user == null) return NotFound();

        user.Avatar = fileBytes;
        await _db.SaveChangesAsync();

        _logger.LogInformation("Аватар загружен для пользователя: {UserId}", userId);
        return Ok(new { message = "Аватар успешно загружен" });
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

    [HttpGet("me/addresses")]
    public async Task<ActionResult<IEnumerable<AddressResponse>>> GetAddresses()
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
                     ?? User.FindFirstValue("sub")!);

        var addresses = await _db.UserAddresses
            .Where(a => a.UserId == userId)
            .Select(a => new AddressResponse(a.Id, a.City, a.Street, a.Building, a.Apartment, a.IsDefault))
            .ToListAsync();

        return Ok(addresses);
    }

    [HttpPost("me/addresses")]
    public async Task<IActionResult> AddAddress([FromBody] AddAddressRequest request)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
                     ?? User.FindFirstValue("sub")!);

        // Если новый адрес должен быть по умолчанию, сбрасываем старый флаг у других адресов
        if (request.IsDefault)
        {
            var existingDefaults = await _db.UserAddresses
                .Where(a => a.UserId == userId && a.IsDefault)
                .ToListAsync();

            foreach (var addr in existingDefaults)
                addr.IsDefault = false;
        }

        var address = new UserAddress
        {
            UserId = userId,
            City = request.City,
            Street = request.Street,
            Building = request.Building,
            Apartment = request.Apartment,
            IsDefault = request.IsDefault
        };

        _db.UserAddresses.Add(address);
        await _db.SaveChangesAsync();

        _logger.LogInformation("Адрес добавлен для пользователя: {UserId}", userId);

        return Ok(new AddressResponse(address.Id, address.City, address.Street,
            address.Building, address.Apartment, address.IsDefault));
    }

    // удалить конкретный адрес по ID
    [HttpDelete("me/addresses/{id}")]
    public async Task<IActionResult> DeleteAddress(Guid id)
    {
        if (id == Guid.Empty)
            return BadRequest(new { message = "Некорректный идентификатор адреса" });

        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
                     ?? User.FindFirstValue("sub")!);

        var address = await _db.UserAddresses
            .FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId);

        if (address == null)
            return NotFound(new { message = "Адрес не найден" });

        _db.UserAddresses.Remove(address);
        await _db.SaveChangesAsync();

        _logger.LogInformation("Адрес {AddressId} удален пользователем {UserId}", id, userId);

        return NoContent();
    }

    // удалить дефолтный адрес
    [HttpDelete("me/addresses/default")]
    public async Task<IActionResult> DeleteDefaultAddress()
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
                     ?? User.FindFirstValue("sub")!);

        var address = await _db.UserAddresses
            .FirstOrDefaultAsync(a => a.UserId == userId && a.IsDefault);

        if (address == null)
            return NotFound(new { message = "Адрес по умолчанию не найден" });

        _db.UserAddresses.Remove(address);
        await _db.SaveChangesAsync();

        _logger.LogInformation("Default address {AddressId} deleted by user {UserId}", address.Id, userId);

        return NoContent();
    }

    // удалить адрес по порядковому номеру
    [HttpDelete("me/addresses/by-number/{number}")]
    public async Task<IActionResult> DeleteAddressByNumber(int number)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
                     ?? User.FindFirstValue("sub")!);

        var addresses = await _db.UserAddresses
            .Where(a => a.UserId == userId)
            .OrderByDescending(a => a.IsDefault)
            .ThenBy(a => a.Id)
            .ToListAsync();

        if (number < 1 || number > addresses.Count)
            return BadRequest(new { message = "Адрес с таким номером не найден" });

        var address = addresses[number - 1];

        _db.UserAddresses.Remove(address);
        await _db.SaveChangesAsync();

        _logger.LogInformation("Адрес {AddressId} (номер {Number}) удален пользователем {UserId}",
            address.Id, number, userId);

        return NoContent();
    }

    // удалить адрес по городу и улице
    [HttpDelete("me/addresses/by-location")]
    public async Task<IActionResult> DeleteAddressByLocation([FromQuery] string city, [FromQuery] string street)
    {
        if (string.IsNullOrWhiteSpace(city) || string.IsNullOrWhiteSpace(street))
            return BadRequest(new { message = "Город и улица обязательны" });

        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
                     ?? User.FindFirstValue("sub")!);

        var address = await _db.UserAddresses
            .FirstOrDefaultAsync(a => a.UserId == userId
                                      && a.City.ToLower() == city.ToLower()
                                      && a.Street.ToLower() == street.ToLower());

        if (address == null)
            return NotFound(new { message = "Адрес с таким городом и улицей не найден" });

        _db.UserAddresses.Remove(address);
        await _db.SaveChangesAsync();

        _logger.LogInformation("Адрес {AddressId} ({City}, {Street}) удален пользователем {UserId}",
            address.Id, address.City, address.Street, userId);

        return NoContent();
    }
}