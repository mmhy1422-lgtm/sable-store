using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace SableStore;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(SableDbContext db, AuthService auth) : ControllerBase
{
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterDto dto)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(u => u.Email == email)) return Conflict(new { message = "البريد مستخدم بالفعل" });
        var (hash, salt) = auth.HashPassword(dto.Password);
        var user = new UserAccount { Name = dto.Name.Trim(), Email = email, PasswordHash = hash, PasswordSalt = salt, Role = "Member" };
        db.Users.Add(user); await db.SaveChangesAsync();
        return Ok(new { token = auth.CreateToken(user), user = new { user.Id, user.Name, user.Email, user.Role } });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginDto dto)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (user is null || !auth.VerifyPassword(dto.Password, user.PasswordHash, user.PasswordSalt))
            return Unauthorized(new { message = "بيانات الدخول غير صحيحة" });
        return Ok(new { token = auth.CreateToken(user), user = new { user.Id, user.Name, user.Email, user.Role } });
    }
}

[ApiController]
[Route("api")]
public sealed class StoreController(SableDbContext db) : ControllerBase
{
    [HttpGet("sections")] public async Task<IActionResult> Sections() => Ok(await db.Sections.AsNoTracking().OrderBy(x => x.Id).ToListAsync());
    [HttpGet("products")] public async Task<IActionResult> Products() => Ok(await db.Products.AsNoTracking().OrderBy(x => x.Id).ToListAsync());
    [HttpGet("settings")] public async Task<IActionResult> Settings() => Ok(await db.Settings.AsNoTracking().FirstOrDefaultAsync());

    [HttpPost("orders")]
    public async Task<IActionResult> CreateOrder(CreateOrderDto dto)
    {
        if (dto.Items.Count == 0) return BadRequest(new { message = "السلة فارغة" });
        var ids = dto.Items.Select(i => i.ProductId).Distinct().ToList();
        var products = await db.Products.Where(p => ids.Contains(p.Id)).ToListAsync();
        decimal subtotal = 0;
        var items = new List<object>();
        foreach (var item in dto.Items)
        {
            var product = products.FirstOrDefault(p => p.Id == item.ProductId);
            if (product is null) continue;
            subtotal += product.Price * item.Quantity;
            items.Add(new { product.Id, product.NameAr, product.NameEn, product.Price, item.Quantity });
        }
        var hasMember = User.Identity?.IsAuthenticated == true && User.IsInRole("Member");
        var discount = hasMember ? subtotal * .10m : 0;
        var order = new StoreOrder
        {
            CustomerName = string.IsNullOrWhiteSpace(dto.CustomerName) ? "زائر" : dto.CustomerName!,
            Email = dto.Email ?? "",
            Subtotal = subtotal,
            Discount = discount,
            Total = subtotal - discount,
            ItemsJson = JsonSerializer.Serialize(items)
        };
        db.Orders.Add(order); await db.SaveChangesAsync();
        return Ok(order);
    }
}

[Authorize(Roles = "Admin")]
[ApiController]
[Route("api/admin")]
public sealed class AdminController(SableDbContext db) : ControllerBase
{
    [HttpPost("uploads")]
    [RequestSizeLimit(52_428_800)]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Uploads([FromForm] IFormFileCollection files)
    {
        if (files.Count == 0) return BadRequest(new { message = "لم يتم اختيار ملفات" });
        var uploadRoot = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
        Directory.CreateDirectory(uploadRoot);
        var allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
        var urls = new List<string>();
        foreach (var file in files)
        {
            var ext = Path.GetExtension(file.FileName);
            if (!allowed.Contains(ext) || file.Length > 10_485_760)
                return BadRequest(new { message = "الصورة يجب أن تكون JPG أو PNG أو WebP أو GIF وأقل من 10 ميجابايت" });
            var name = $"{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
            await using var stream = System.IO.File.Create(Path.Combine(uploadRoot, name));
            await file.CopyToAsync(stream);
            urls.Add($"/uploads/{name}");
        }
        return Ok(new { urls });
    }

    [HttpGet("orders")] public async Task<IActionResult> Orders() => Ok(await db.Orders.AsNoTracking().OrderByDescending(x => x.CreatedAt).ToListAsync());
    [HttpPut("orders/{id:int}/status")] public async Task<IActionResult> UpdateOrder(int id, UpdateOrderStatusDto dto)
    {
        var order = await db.Orders.FindAsync(id); if (order is null) return NotFound();
        order.Status = dto.Status; await db.SaveChangesAsync(); return Ok(order);
    }

    [HttpPost("sections")] public async Task<IActionResult> AddSection(SectionDto dto)
    {
        var section = new Section { Key = dto.Key, NameAr = dto.NameAr, NameEn = dto.NameEn };
        db.Sections.Add(section); await db.SaveChangesAsync(); return Ok(section);
    }
    [HttpPut("sections/{id:int}")] public async Task<IActionResult> UpdateSection(int id, SectionDto dto)
    {
        var section = await db.Sections.FindAsync(id); if (section is null) return NotFound();
        section.Key = dto.Key; section.NameAr = dto.NameAr; section.NameEn = dto.NameEn;
        await db.SaveChangesAsync(); return Ok(section);
    }
    [HttpDelete("sections/{id:int}")] public async Task<IActionResult> DeleteSection(int id)
    {
        var section = await db.Sections.FindAsync(id); if (section is null) return NotFound();
        db.Sections.Remove(section); await db.SaveChangesAsync(); return NoContent();
    }

    [HttpPost("products")] public async Task<IActionResult> AddProduct(ProductDto dto)
    {
        var product = new Product { NameAr = dto.NameAr, NameEn = dto.NameEn, CategoryKey = dto.CategoryKey, Price = dto.Price, Sizes = dto.Sizes, Gallery = JsonSerializer.Serialize(dto.Gallery), SizeGuide = dto.SizeGuide, DescriptionAr = dto.DescriptionAr, DescriptionEn = dto.DescriptionEn, Badge = dto.Badge, Stock = dto.Stock };
        db.Products.Add(product); await db.SaveChangesAsync(); return Ok(product);
    }
    [HttpPut("products/{id:int}")] public async Task<IActionResult> UpdateProduct(int id, ProductDto dto)
    {
        var product = await db.Products.FindAsync(id); if (product is null) return NotFound();
        product.NameAr=dto.NameAr; product.NameEn=dto.NameEn; product.CategoryKey=dto.CategoryKey; product.Price=dto.Price; product.Sizes=dto.Sizes; product.Gallery=JsonSerializer.Serialize(dto.Gallery); product.SizeGuide=dto.SizeGuide; product.DescriptionAr=dto.DescriptionAr; product.DescriptionEn=dto.DescriptionEn; product.Badge=dto.Badge; product.Stock=dto.Stock;
        await db.SaveChangesAsync(); return Ok(product);
    }
    [HttpDelete("products/{id:int}")] public async Task<IActionResult> DeleteProduct(int id)
    {
        var product = await db.Products.FindAsync(id); if (product is null) return NotFound();
        db.Products.Remove(product); await db.SaveChangesAsync(); return NoContent();
    }

    [HttpPut("settings")]
    public async Task<IActionResult> UpdateSettings(SettingsDto dto)
    {
        var settings = await db.Settings.FirstOrDefaultAsync() ?? new StoreSettings();
        if (settings.Id == 0) db.Settings.Add(settings);
        settings.StoreName=dto.StoreName; settings.FreeShippingMinimum=dto.FreeShippingMinimum; settings.HeroTitleAr=dto.HeroTitleAr; settings.HeroTitleEn=dto.HeroTitleEn; settings.HeroImage=dto.HeroImage; settings.StoryImage=dto.StoryImage; settings.AccentColor=dto.AccentColor;
        await db.SaveChangesAsync(); return Ok(settings);
    }
}
