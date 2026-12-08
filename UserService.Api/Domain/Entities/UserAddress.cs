namespace UserService.Api.Domain.Entities;

public class UserAddress
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string City { get; set; } = null!;
    public string Street { get; set; } = null!;
    public string Building { get; set; } = null!;
    public string? Apartment { get; set; }
    public bool IsDefault { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
}