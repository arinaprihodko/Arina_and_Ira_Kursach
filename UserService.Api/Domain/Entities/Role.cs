namespace UserService.Api.Domain.Entities;

public class Role
{
    public int Id { get; set; }
    public string Name { get; set; } = null!; // Buyer, Seller, Admin
    public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
}