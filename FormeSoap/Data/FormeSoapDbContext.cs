using Microsoft.EntityFrameworkCore;
using FormeSoap.Models;

namespace FormeSoap.Data
{
    public class FormeSoapDbContext : DbContext
    {
        public FormeSoapDbContext(DbContextOptions<FormeSoapDbContext> options)
            : base(options)
        {
        }

        public DbSet<User> Users { get; set; } = null!;
        public DbSet<Category> Categories { get; set; } = null!;
        public DbSet<Product> Products { get; set; } = null!;
        public DbSet<Order> Orders { get; set; } = null!;
        public DbSet<OrderItem> OrderItems { get; set; } = null!;
        public DbSet<Workshop> Workshops { get; set; } = null!;
        public DbSet<WorkshopSession> WorkshopSessions { get; set; } = null!;
        public DbSet<WorkshopBooking> WorkshopBookings { get; set; } = null!;
        public DbSet<BlogPost> BlogPosts { get; set; } = null!;
        public DbSet<PageImage> PageImages { get; set; } = null!;
        public DbSet<Voucher> Vouchers { get; set; } = null!;
        public DbSet<UserVoucher> UserVouchers { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Product>()
                .HasOne(p => p.Category)
                .WithMany(c => c.Products)
                .HasForeignKey(p => p.CategoryId);

            modelBuilder.Entity<Order>()
                .HasOne(o => o.User)
                .WithMany(u => u.Orders)
                .HasForeignKey(o => o.UserId);

            modelBuilder.Entity<OrderItem>()
                .HasOne(oi => oi.Order)
                .WithMany(o => o.OrderItems)
                .HasForeignKey(oi => oi.OrderId);

            modelBuilder.Entity<OrderItem>()
                .HasOne(oi => oi.Product)
                .WithMany()
                .HasForeignKey(oi => oi.ProductId);

            modelBuilder.Entity<WorkshopSession>()
                .HasOne(ws => ws.Workshop)
                .WithMany(w => w.Sessions)
                .HasForeignKey(ws => ws.WorkshopId);

            modelBuilder.Entity<WorkshopBooking>()
                .HasOne(wb => wb.Session)
                .WithMany(ws => ws.Bookings)
                .HasForeignKey(wb => wb.SessionId);

            modelBuilder.Entity<WorkshopBooking>()
                .HasOne(wb => wb.User)
                .WithMany()
                .HasForeignKey(wb => wb.UserId)
                .IsRequired(false);

            modelBuilder.Entity<Voucher>()
                .HasIndex(v => v.Code)
                .IsUnique();

            modelBuilder.Entity<UserVoucher>()
                .HasIndex(uv => new { uv.UserId, uv.VoucherId })
                .IsUnique();
        }
    }
}
