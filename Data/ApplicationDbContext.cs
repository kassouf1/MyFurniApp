using FurniApp.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace FurniApp.Data
{
    public class ApplicationDbContext : IdentityDbContext<IdentityUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Product>().HasData(
                new Product { Id = 1, Title = "Nordic Chair", Price = 50, Image = "product-1.png" },
                new Product { Id = 2, Title = "Kruzo Aero Chair", Price = 78, Image = "product-2.png" },
                new Product { Id = 3, Title = "Ergonomic Chair", Price = 43, Image = "product-3.png" }
            );

            var adminId = "1";
            var roleId = "100";

            var adminRole = new IdentityRole
            {
                Id = roleId,
                Name = "Admin",
                NormalizedName = "ADMIN"
            };

            var adminUser = new IdentityUser
            {
                Id = adminId,
                UserName = "admin@admin.com",
                NormalizedUserName = "ADMIN@ADMIN.COM",
                Email = "admin@admin.com",
                NormalizedEmail = "ADMIN@ADMIN.COM",
                EmailConfirmed = true,
                SecurityStamp = Guid.NewGuid().ToString("D")
            };

            var hasher = new PasswordHasher<IdentityUser>();
            var adminPasswordHash = hasher.HashPassword(adminUser, "admin");
            adminUser.PasswordHash = adminPasswordHash;

            modelBuilder.Entity<IdentityRole>().HasData(adminRole);
            modelBuilder.Entity<IdentityUser>().HasData(adminUser);
            modelBuilder.Entity<IdentityUserRole<string>>().HasData(new IdentityUserRole<string>
            {
                RoleId = roleId,
                UserId = adminId
            });

            modelBuilder.Entity<UserAccount>().HasData(new UserAccount
            {
                Id = 1,
                Username = "Admin",
                Email = adminUser.Email!,
                Password = adminPasswordHash,
                IdentityUserId = adminId
            });
        }

        public DbSet<UserAccount> UserAccounts { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<CartItem> CartItems { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }
        public DbSet<ContactMessage> ContactMessages { get; set; }
    }
}
