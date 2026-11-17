using Microsoft.EntityFrameworkCore;
using OrderSystem.Models;

namespace OrderSystem.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {

        }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }
        public DbSet<MenuItem> MenuItems { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            
            modelBuilder.Entity<Order>().Property(e => e.OrderStatus).HasConversion<string>();
            modelBuilder.Entity<Order>().Property(e => e.OrderType).HasConversion<string>();

            
            modelBuilder.Entity<MenuItem>().Property(m => m.Price).HasPrecision(10, 2);
            modelBuilder.Entity<OrderItem>().Property(o => o.UnitPrice).HasPrecision(10, 2);

        }
    }
}
