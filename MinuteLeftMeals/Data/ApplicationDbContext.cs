using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using MinuteLeftMeals.Models;

namespace MinuteLeftMeals.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }
        public DbSet<Buyer> Buyers => Set<Buyer>();
        public DbSet<Seller> Sellers => Set<Seller>();
        public DbSet<Item> Items => Set<Item>();
        public DbSet<Batch> Batches => Set<Batch>();
        public DbSet<Reservation> Reservations => Set<Reservation>();
        public DbSet<Pickup> Pickups => Set<Pickup>();
        public DbSet<Review> Reviews => Set<Review>();
        public DbSet<Catalog> Catalogs => Set<Catalog>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Enforce unique phone numbers across all users (SQLite allows multiple NULLs by default)
            builder.Entity<ApplicationUser>()
                .HasIndex(u => u.PhoneNumber)
                .IsUnique();

            builder.Entity<Seller>()
                .HasMany(s => s.Items)
                .WithOne(i => i.Seller)
                .HasForeignKey(i => i.SellerId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Seller>()
                .HasMany(s => s.Batches)
                .WithOne(b => b.Seller)
                .HasForeignKey(b => b.SellerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Seller>()
                .HasMany(s => s.Catalogs)
                .WithOne(c => c.Seller)
                .HasForeignKey(c => c.SellerId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Item>()
                .HasMany(i => i.Batches)
                .WithOne(b => b.Item)
                .HasForeignKey(b => b.ItemId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Item>()
                .HasOne(i => i.Catalog)
                .WithMany(c => c.Items)
                .HasForeignKey(i => i.CatalogId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.Entity<Reservation>()
                .HasOne(r => r.Buyer)
                .WithMany()
                .HasForeignKey(r => r.BuyerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Pickup>()
                .HasOne(p => p.Reservation)
                .WithMany()
                .HasForeignKey(p => p.ReservationId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Review>()
                .HasOne(r => r.Reservation)
                .WithMany()
                .HasForeignKey(r => r.ReservationId)
                .OnDelete(DeleteBehavior.Cascade);

            // Decimal precision
            builder.Entity<Item>()
                .Property(i => i.Price)
                .HasPrecision(18, 2);

            builder.Entity<Reservation>()
                .Property(r => r.UnitPriceAtReservation)
                .HasPrecision(18, 2);

            builder.Entity<Batch>()
                .Property(b => b.InitialDiscountPercent)
                .HasPrecision(5, 4); // up to 99.99% as 0.9999

            builder.Entity<Batch>()
                .Property(b => b.FinalDiscountPercent)
                .HasPrecision(5, 4);

            builder.Entity<Batch>()
                .Property(b => b.IncreaseIntervalMinutes)
                .HasDefaultValue(60);

            builder.Entity<Batch>()
                .HasOne(b => b.Catalog)
                .WithMany(c => c.Batches)
                .HasForeignKey(b => b.CatalogId)
                .OnDelete(DeleteBehavior.SetNull);
        }
    }
}


