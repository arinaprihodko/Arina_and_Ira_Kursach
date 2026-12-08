using UserService.Api.Domain.Entities;

namespace UserService.Api.Application.Interfaces;

public interface ITokenService
{
    string GenerateAccessToken(User user, IEnumerable<string> roles);
    (string token, RefreshToken entity) GenerateRefreshToken(Guid userId);
    Guid? ValidateAccessToken(string token);
}