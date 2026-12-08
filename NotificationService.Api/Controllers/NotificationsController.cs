using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization; 

namespace NotificationService.Api.Controllers;

[ApiController]
[Route("api/notifications")]
public class NotificationsController : ControllerBase
{
    private readonly ILogger<NotificationsController> _logger;

    public NotificationsController(ILogger<NotificationsController> logger)
    {
        _logger = logger;
    }

    [HttpGet("health")]
    [AllowAnonymous]
    public IActionResult Health()
    {
        return Ok(new { status = "Healthy" });
    }

    [HttpPost("test-email")]
    [Authorize(Roles = "Admin,Moderator")] 
    public IActionResult TestEmail([FromBody] TestEmailRequest request)
    {
        // Простая валидация имейла
        if (string.IsNullOrWhiteSpace(request.Email) || !request.Email.Contains("@"))
            return BadRequest(new { message = "Неверный адрес email" });

        // Имитация отправки
        _logger.LogInformation("[ТЕСТ] Отправка письма на {Email}...", request.Email);

        return Ok(new { message = "Email отправлен" });
    }
}

public record TestEmailRequest(string Email);