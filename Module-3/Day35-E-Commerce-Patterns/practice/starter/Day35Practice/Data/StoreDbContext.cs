using Microsoft.EntityFrameworkCore;
using Day35Practice.Models;

namespace Day35Practice.Data;

public class StoreDbContext(DbContextOptions<StoreDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Order -> OrderItems relationship
        modelBuilder.Entity<Order>()
            .HasMany(o => o.Items)
            .WithOne(oi => oi.Order)
            .HasForeignKey(oi => oi.OrderId);

        // OrderItem -> Product relationship
        modelBuilder.Entity<OrderItem>()
            .HasOne(oi => oi.Product)
            .WithMany()
            .HasForeignKey(oi => oi.ProductId);

        // Seed 8 products with stock quantities 10-100
        modelBuilder.Entity<Product>().HasData(
            new Product { Id = 1, Name = "Wireless Mouse", Price = 29.99m, StockQuantity = 25 },
            new Product { Id = 2, Name = "USB-C Hub", Price = 49.99m, StockQuantity = 40 },
            new Product { Id = 3, Name = "Mechanical Keyboard", Price = 89.99m, StockQuantity = 15 },
            new Product { Id = 4, Name = "Monitor Stand", Price = 34.99m, StockQuantity = 30 },
            new Product { Id = 5, Name = "Webcam HD", Price = 79.99m, StockQuantity = 20 },
            new Product { Id = 6, Name = "Laptop Sleeve", Price = 19.99m, StockQuantity = 50 },
            new Product { Id = 7, Name = "Noise-Cancelling Headphones", Price = 149.99m, StockQuantity = 10 },
            new Product { Id = 8, Name = "Portable SSD 1TB", Price = 109.99m, StockQuantity = 100 }
        );
    }
}
