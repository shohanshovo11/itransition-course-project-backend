using backend.Models;
using Microsoft.EntityFrameworkCore;

namespace backend.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Inventory> Inventories { get; set; }
        public DbSet<Tag> Tags { get; set; }
        public DbSet<CustomField> CustomFields { get; set; }
        public DbSet<Item> Items { get; set; }
        public DbSet<CustomFieldValue> CustomFieldValues { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // User configuration
            modelBuilder.Entity<User>()
                .HasIndex(u => u.Email)
                .IsUnique();

            // Inventory configuration
            modelBuilder.Entity<Inventory>()
                .HasIndex(i => i.CustomId)
                .IsUnique();

            modelBuilder.Entity<Inventory>()
                .HasOne(i => i.CreatedByUser)
                .WithMany()
                .HasForeignKey(i => i.CreatedBy)
                .HasPrincipalKey(u => u.Id)
                .OnDelete(DeleteBehavior.NoAction);

            // Tag configuration
            modelBuilder.Entity<Tag>()
                .HasIndex(t => t.Name)
                .IsUnique();

            // Many-to-many relationship between Inventory and Tag
            modelBuilder.Entity<Inventory>()
                .HasMany(i => i.Tags)
                .WithMany(t => t.Inventories)
                .UsingEntity("InventoryTags");

            // CustomField configuration
            modelBuilder.Entity<CustomField>()
                .HasOne(cf => cf.Inventory)
                .WithMany(i => i.CustomFields)
                .HasForeignKey(cf => cf.InventoryId);

            // Enum conversions
            modelBuilder.Entity<Inventory>()
                .Property(i => i.Category)
                .HasConversion<string>();

            modelBuilder.Entity<CustomField>()
                .Property(cf => cf.Type)
                .HasConversion<string>();

            // Item configuration
            modelBuilder.Entity<Item>()
                .HasOne(i => i.Inventory)
                .WithMany(inv => inv.Items)
                .HasForeignKey(i => i.InventoryId);

            modelBuilder.Entity<Item>()
                .HasOne(i => i.CreatedByUser)
                .WithMany()
                .HasForeignKey(i => i.CreatedBy)
                .HasPrincipalKey(u => u.Id)
                .OnDelete(DeleteBehavior.NoAction);

            // Many-to-many relationship between Item and Tag
            modelBuilder.Entity<Item>()
                .HasMany(i => i.Tags)
                .WithMany(t => t.Items)
                .UsingEntity("ItemTags");

            // CustomFieldValue configuration with NO ACTION to prevent cascade conflicts
            modelBuilder.Entity<CustomFieldValue>()
                .HasOne(cfv => cfv.Item)
                .WithMany(i => i.CustomFieldValues)
                .HasForeignKey(cfv => cfv.ItemId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<CustomFieldValue>()
                .HasOne(cfv => cfv.CustomField)
                .WithMany(cf => cf.CustomFieldValues)
                .HasForeignKey(cfv => cfv.CustomFieldId)
                .OnDelete(DeleteBehavior.NoAction);

            // Ensure unique constraint on CustomFieldValue (one value per field per item)
            modelBuilder.Entity<CustomFieldValue>()
                .HasIndex(cfv => new { cfv.ItemId, cfv.CustomFieldId })
                .IsUnique();

            // Decimal precision for CustomFieldValue numeric values
            modelBuilder.Entity<CustomFieldValue>()
                .Property(cfv => cfv.NumericValue)
                .HasPrecision(18, 4);
        }
    }
}
