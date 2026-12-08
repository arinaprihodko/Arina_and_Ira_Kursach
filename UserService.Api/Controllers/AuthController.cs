using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UserService.Api.Application.DTOs;
using UserService.Api.Application.Interfaces;
using UserService.Api.Domain.Entities;
using UserService.Api.Infrastructure.Persistence;

namespace UserService.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly UserDbContext _db;
    private readonly ITokenService _tokens;
    private readonly ILogger<AuthController> _logger;

    public AuthController(UserDbContext db, ITokenService tokens, ILogger<AuthController> logger)
    {
        _db = db;
        _tokens = tokens;
        _logger = logger;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        if (await _db.Users.AnyAsync(u => u.Email == request.Email))
            return BadRequest(new { message = "Email already exists" });

        var user = new User
        {
            Email = request.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            FullName = request.FullName
        };

        // ВСЕГДА даем роль "User" при регистрации
        var userRole = await _db.Roles.FirstOrDefaultAsync(r => r.Name == "User");
        if (userRole == null) return BadRequest(new { message = "Default role 'User' not found" });

        user.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = userRole.Id });

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        _logger.LogInformation("User registered: {Email} with role User", user.Email);
        return CreatedAtAction(nameof(Register), new { id = user.Id });
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequest request)
    {
        var user = await _db.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Email == request.Email);

        if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            return Unauthorized(new { message = "Invalid credentials" });

        if (!user.IsActive)
            return Unauthorized(new { message = "Account is deactivated" });

        var roles = user.UserRoles.Select(ur => ur.Role.Name);
        var access = _tokens.GenerateAccessToken(user, roles);
        var (refreshRaw, refreshEntity) = _tokens.GenerateRefreshToken(user.Id);

        _db.RefreshTokens.Add(refreshEntity);
        await _db.SaveChangesAsync();

        return Ok(new AuthResponse(access, refreshRaw, DateTime.UtcNow.AddMinutes(15)));
    }

    [HttpPost("refresh")]
    public async Task<ActionResult<AuthResponse>> Refresh([FromBody] RefreshRequest request)
    {
        var hash = Convert.ToBase64String(
            System.Security.Cryptography.SHA256.HashData(
                System.Text.Encoding.UTF8.GetBytes(request.RefreshToken)));

        var token = await _db.RefreshTokens
            .Include(t => t.User).ThenInclude(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(t => t.TokenHash == hash && t.RevokedAt == null);

        if (token == null || token.ExpiresAt < DateTime.UtcNow)
            return Unauthorized(new { message = "Invalid or expired refresh token" });

        token.RevokedAt = DateTime.UtcNow;
        var roles = token.User.UserRoles.Select(ur => ur.Role.Name);
        var newAccess = _tokens.GenerateAccessToken(token.User, roles);
        var (newRefreshRaw, newRefreshEntity) = _tokens.GenerateRefreshToken(token.UserId);

        _db.RefreshTokens.Add(newRefreshEntity);
        await _db.SaveChangesAsync();

        return Ok(new AuthResponse(newAccess, newRefreshRaw, DateTime.UtcNow.AddMinutes(15)));
    }
}