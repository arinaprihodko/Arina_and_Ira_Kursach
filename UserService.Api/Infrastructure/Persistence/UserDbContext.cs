using Microsoft.EntityFrameworkCore;
using UserService.Api.Domain.Entities;

namespace UserService.Api.Infrastructure.Persistence;

public class UserDbContext : DbContext
{
    public UserDbContext(DbContextOptions<UserDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<UserAddress> UserAddresses => Set<UserAddress>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // 1. USER
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users_Kursach");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("Id_Users");
            entity.Property(e => e.Email).HasColumnName("Email").IsRequired().HasMaxLength(255);
            entity.Property(e => e.PasswordHash).HasColumnName("Password").IsRequired();
            entity.Property(e => e.FullName).HasColumnName("Full_Name").IsRequired().HasMaxLength(100);
            entity.Property(e => e.Phone).HasColumnName("Phone").HasMaxLength(17);
            entity.Property(e => e.Avatar).HasColumnName("Avatar");
            entity.Property(e => e.IsActive).HasColumnName("Is_Active");
            entity.Property(e => e.CreatedAt).HasColumnName("Created_At");

            entity.HasIndex(e => e.Email).IsUnique();
        });

        // 2. ROLE
        modelBuilder.Entity<Role>(entity =>
        {
            entity.ToTable("Roles");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("Id_Roles");
            entity.Property(e => e.Name).HasColumnName("Name").IsRequired().HasMaxLength(50);

            entity.HasData(
                new Role { Id = 1, Name = "User" },
                new Role { Id = 2, Name = "Moderator" },
                new Role { Id = 3, Name = "Admin" }
            );
        });

        // 3. USER ROLE
        modelBuilder.Entity<UserRole>(entity =>
        {
            entity.ToTable("Roles_Users");
            entity.HasKey(e => e.Id); 
            entity.Property(e => e.Id).HasColumnName("Id_Roles_Users"); 
            entity.Property(e => e.UserId).HasColumnName("Users_Id");
            entity.Property(e => e.RoleId).HasColumnName("Roles_Id");
            entity.Property(e => e.AssignedAt).HasColumnName("Assigned_At");

            entity.HasOne(e => e.User).WithMany(u => u.UserRoles).HasForeignKey(e => e.UserId);
            entity.HasOne(e => e.Role).WithMany(r => r.UserRoles).HasForeignKey(e => e.RoleId);
        });

        // 4. USER ADDRESS
        modelBuilder.Entity<UserAddress>(entity =>
        {
            entity.ToTable("UsersAddress");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id).HasColumnName("Id_UsersAddress");
            entity.Property(e => e.City).HasColumnName("City").IsRequired().HasMaxLength(255);
            entity.Property(e => e.Street).HasColumnName("Street").IsRequired().HasMaxLength(255);
            entity.Property(e => e.Building).HasColumnName("Building").IsRequired().HasMaxLength(255);
            entity.Property(e => e.Apartment).HasColumnName("Apartment").HasMaxLength(255);
            entity.Property(e => e.IsDefault).HasColumnName("Is_Default");
            entity.Property(e => e.UserId).HasColumnName("Users_Id");

            entity.HasOne(e => e.User).WithMany(u => u.Addresses).HasForeignKey(e => e.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // 5. REFRESH TOKEN
        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.ToTable("Refresh_Tokens");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id).HasColumnName("Id_Refresh_Tokens");
            entity.Property(e => e.UserId).HasColumnName("Users_Id");
            entity.Property(e => e.TokenHash).HasColumnName("Token_Hash").IsRequired();
            entity.Property(e => e.ExpiresAt).HasColumnName("Expires_At");
            entity.Property(e => e.CreatedAt).HasColumnName("Created_At");
            entity.Property(e => e.RevokedAt).HasColumnName("Revoked_At");

            entity.HasOne(e => e.User).WithMany(u => u.RefreshTokens).HasForeignKey(e => e.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // 6. PASSWORD RESET TOKEN
        modelBuilder.Entity<PasswordResetToken>(entity =>
        {
            entity.ToTable("Password_Reset_Tokens");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id).HasColumnName("Id_Password_Reset_Tokens");
            entity.Property(e => e.UserId).HasColumnName("Users_Id");
            entity.Property(e => e.TokenHash).HasColumnName("Token_Hash").IsRequired().HasMaxLength(255);
            entity.Property(e => e.ExpiresAt).HasColumnName("Expires_At");
            entity.Property(e => e.IsUsed).HasColumnName("Is_Used");
            entity.Property(e => e.CreatedAt).HasColumnName("Created_At");

            entity.HasOne(e => e.User).WithMany(u => u.PasswordResetTokens).HasForeignKey(e => e.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }
}