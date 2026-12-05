using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using SmartMenu.API.Auth;
using SmartMenu.API.Data;
using SmartMenu.API.Hubs;
using SmartMenu.API.Models;

var builder = WebApplication.CreateBuilder(args);

// ---------- JWT ayarları ----------
var jwtSettings = builder.Configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>() ?? new JwtSettings();
if (string.IsNullOrWhiteSpace(jwtSettings.Key))
{
    if (!builder.Environment.IsDevelopment())
    {
        throw new InvalidOperationException(
            "Jwt:Key tanımlı değil. Üretimde Jwt__Key ortam değişkeni ile en az 32 karakterlik bir anahtar verin.");
    }

    // Geliştirme ortamında anahtar verilmediyse geçici bir anahtar üret.
    // Uygulama her yeniden başladığında eski token'lar geçersiz olur.
    jwtSettings.Key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
    Console.WriteLine("UYARI: Jwt:Key tanımlı değil, geçici bir geliştirme anahtarı üretildi.");
}
if (Encoding.UTF8.GetByteCount(jwtSettings.Key) < 32)
{
    throw new InvalidOperationException("Jwt:Key en az 32 byte (256 bit) olmalı.");
}

builder.Services.Configure<JwtSettings>(options =>
{
    options.Issuer = jwtSettings.Issuer;
    options.Audience = jwtSettings.Audience;
    options.Key = jwtSettings.Key;
    options.ExpiresMinutes = jwtSettings.ExpiresMinutes;
});
builder.Services.AddSingleton<ITokenService, TokenService>();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtSettings.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            NameClaimType = ClaimTypes.Name,
            RoleClaimType = ClaimTypes.Role
        };
    });
builder.Services.AddAuthorization();

// ---------- CORS ----------
// İzin verilen adresler appsettings.json -> Cors:AllowedOrigins içinden okunur.
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                     ?? new[] { "http://localhost:5173" };
builder.Services.AddCors(options =>
{
    options.AddPolicy("ClientPolicy", policy => policy
        .WithOrigins(allowedOrigins)
        .AllowAnyMethod()
        .AllowAnyHeader()
        .AllowCredentials()); // SignalR için gerekli
});

// ---------- Veritabanı, SignalR, Controller'lar ----------
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddSignalR();
builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
});

// ---------- Swagger (Bearer token desteğiyle) ----------
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "SmartMenu API", Version = "v1" });
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "POST /api/Auth/login ile aldığınız token'ı girin."
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// ---------- İlk kurulum: hiç kullanıcı yoksa bir Admin oluştur ----------
await SeedAdminAsync(app);

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseStaticFiles(); // Yüklenen ürün görsellerinin tarayıcıda görünmesi için
app.UseCors("ClientPolicy");
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<MenuHub>("/menuHub");

app.Run();

static async Task SeedAdminAsync(WebApplication app)
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    try
    {
        if (await db.Users.AnyAsync()) return;

        var username = config["Seed:AdminUsername"] ?? "admin";
        var password = config["Seed:AdminPassword"];
        if (string.IsNullOrWhiteSpace(password))
        {
            if (!app.Environment.IsDevelopment())
            {
                logger.LogWarning("Kullanıcı yok ve Seed:AdminPassword tanımlı değil; Admin oluşturulmadı.");
                return;
            }
            password = "1234"; // Sadece geliştirme ortamı için demo şifre
        }

        db.Users.Add(new User { Username = username, Password = PasswordHasher.Hash(password), Role = Roles.Admin });
        await db.SaveChangesAsync();
        logger.LogInformation("İlk Admin kullanıcısı oluşturuldu: {Username}", username);
    }
    catch (Exception ex)
    {
        // Veritabanı henüz oluşturulmadıysa (dotnet ef database update yapılmadıysa) uygulama yine de açılsın.
        logger.LogWarning(ex, "Admin seed adımı atlandı.");
    }
}
