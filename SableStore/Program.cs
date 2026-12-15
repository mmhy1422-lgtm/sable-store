using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SableStore;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddSingleton<AuthService>();

var sqlServer = builder.Configuration.GetConnectionString("SqlServer");
if (!string.IsNullOrWhiteSpace(sqlServer))
    builder.Services.AddDbContext<SableDbContext>(o => o.UseSqlServer(sqlServer));
else
    builder.Services.AddDbContext<SableDbContext>(o => o.UseSqlite(builder.Configuration.GetConnectionString("Sqlite") ?? "Data Source=sable.db"));

var jwtKey = builder.Configuration["Jwt:Key"] ?? "SABLE-LOCAL-DEVELOPMENT-KEY-CHANGE-IN-PRODUCTION-2026";
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });
builder.Services.AddAuthorization();

var app = builder.Build();

if (app.Environment.IsDevelopment()) app.MapOpenApi();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<SableDbContext>();
    db.Database.EnsureCreated();
    if (!db.Sections.Any())
        db.Sections.AddRange(
            new Section { Key = "women", NameAr = "حريمي", NameEn = "Women" },
            new Section { Key = "men", NameAr = "رجالي", NameEn = "Men" },
            new Section { Key = "kids", NameAr = "أطفال", NameEn = "Kids" },
            new Section { Key = "accessories", NameAr = "إكسسوارات", NameEn = "Accessories" },
            new Section { Key = "sale", NameAr = "التخفيضات", NameEn = "Sale" });
    if (!db.Products.Any())
        db.Products.AddRange(
            new Product { NameAr="معطف بليزر لون رمل", NameEn="Sand Blazer Coat", CategoryKey="women", Price=1890, Sizes="S,M,L", Gallery="[\"https://images.unsplash.com/photo-1539533018447-63fcce2678e3?auto=format&fit=crop&w=800&q=85\"]", Badge="جديد" },
            new Product { NameAr="قميص كتان أبيض", NameEn="White Linen Shirt", CategoryKey="men", Price=890, Sizes="M,L,XL", Gallery="[\"https://images.unsplash.com/photo-1602810318383-e386cc2a3ccf?auto=format&fit=crop&w=800&q=85\"]", Badge="الأكثر مبيعًا" },
            new Product { NameAr="فستان كتان طبيعي", NameEn="Natural Linen Dress", CategoryKey="women", Price=1450, Sizes="S,M,XL", Gallery="[\"https://images.unsplash.com/photo-1595777457583-95e059d581b8?auto=format&fit=crop&w=800&q=85\"]", Badge="حصري" });
    if (!db.Settings.Any())
        db.Settings.Add(new StoreSettings());
    if (!db.Users.Any(u => u.Email == "admin@sable.com"))
    {
        var auth = scope.ServiceProvider.GetRequiredService<AuthService>();
        var (hash, salt) = auth.HashPassword("Admin@123");
        db.Users.Add(new UserAccount { Name="SABLE Admin", Email="admin@sable.com", PasswordHash=hash, PasswordSalt=salt, Role="Admin" });
    }
    db.SaveChanges();
}

app.UseDefaultFiles();
app.UseStaticFiles();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapFallbackToFile("index.html");
app.Run();
