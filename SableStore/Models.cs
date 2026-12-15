using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace SableStore;

public sealed class UserAccount
{
    public int Id { get; set; }
    [Required, MaxLength(200)] public string Email { get; set; } = "";
    [Required, MaxLength(200)] public string Name { get; set; } = "";
    [Required] public string PasswordHash { get; set; } = "";
    [Required] public string PasswordSalt { get; set; } = "";
    [Required, MaxLength(20)] public string Role { get; set; } = "Member";
}

public sealed class Section
{
    public int Id { get; set; }
    [Required, MaxLength(100)] public string Key { get; set; } = "";
    [Required, MaxLength(200)] public string NameAr { get; set; } = "";
    [Required, MaxLength(200)] public string NameEn { get; set; } = "";
}

public sealed class Product
{
    public int Id { get; set; }
    [Required, MaxLength(200)] public string NameAr { get; set; } = "";
    [Required, MaxLength(200)] public string NameEn { get; set; } = "";
    [Required, MaxLength(100)] public string CategoryKey { get; set; } = "";
    public decimal Price { get; set; }
    [Required] public string Sizes { get; set; } = "S,M,L";
    [Required] public string Gallery { get; set; } = "";
    public string SizeGuide { get; set; } = "";
    public string DescriptionAr { get; set; } = "";
    public string DescriptionEn { get; set; } = "";
    public string Badge { get; set; } = "جديد";
    public int Stock { get; set; } = 18;
}

public sealed class StoreOrder
{
    public int Id { get; set; }
    [Required, MaxLength(200)] public string CustomerName { get; set; } = "زائر";
    [Required, MaxLength(200)] public string Email { get; set; } = "";
    public decimal Subtotal { get; set; }
    public decimal Discount { get; set; }
    public decimal Total { get; set; }
    [Required] public string ItemsJson { get; set; } = "[]";
    [Required, MaxLength(50)] public string Status { get; set; } = "قيد التجهيز";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class StoreSettings
{
    public int Id { get; set; }
    [Required, MaxLength(200)] public string StoreName { get; set; } = "SABLE";
    public decimal FreeShippingMinimum { get; set; } = 1500;
    [MaxLength(200)] public string HeroTitleAr { get; set; } = "أناقتك تبدأ من هنا";
    [MaxLength(200)] public string HeroTitleEn { get; set; } = "Your style starts here";
    public string HeroImage { get; set; } = "";
    public string StoryImage { get; set; } = "";
    [Required, MaxLength(20)] public string AccentColor { get; set; } = "#62684d";
}

public sealed class SableDbContext(DbContextOptions<SableDbContext> options) : DbContext(options)
{
    public DbSet<UserAccount> Users => Set<UserAccount>();
    public DbSet<Section> Sections => Set<Section>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<StoreOrder> Orders => Set<StoreOrder>();
    public DbSet<StoreSettings> Settings => Set<StoreSettings>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<UserAccount>().HasIndex(x => x.Email).IsUnique();
        b.Entity<Section>().HasIndex(x => x.Key).IsUnique();
        b.Entity<Product>().Property(x => x.Price).HasPrecision(18, 2);
        b.Entity<StoreOrder>().Property(x => x.Subtotal).HasPrecision(18, 2);
        b.Entity<StoreOrder>().Property(x => x.Discount).HasPrecision(18, 2);
        b.Entity<StoreOrder>().Property(x => x.Total).HasPrecision(18, 2);
        b.Entity<StoreSettings>().Property(x => x.FreeShippingMinimum).HasPrecision(18, 2);
    }
}
