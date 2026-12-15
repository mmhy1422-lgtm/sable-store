namespace SableStore;

public sealed record LoginDto(string Email, string Password);
public sealed record RegisterDto(string Name, string Email, string Password);
public sealed record SectionDto(int? Id, string Key, string NameAr, string NameEn);
public sealed record ProductDto(int? Id, string NameAr, string NameEn, string CategoryKey, decimal Price, string Sizes, string[] Gallery, string SizeGuide, string DescriptionAr, string DescriptionEn, string Badge, int Stock);
public sealed record SettingsDto(string StoreName, decimal FreeShippingMinimum, string HeroTitleAr, string HeroTitleEn, string HeroImage, string StoryImage, string AccentColor);
public sealed record OrderItemDto(int ProductId, int Quantity);
public sealed record CreateOrderDto(string? CustomerName, string? Email, List<OrderItemDto> Items);
public sealed record UpdateOrderStatusDto(string Status);
