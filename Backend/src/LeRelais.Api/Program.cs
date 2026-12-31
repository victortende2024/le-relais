using LeRelais.Infrastructure;
using LeRelais.Infrastructure.Auth;
using LeRelais.Infrastructure.MultiTenancy;
using LeRelais.Infrastructure.Persistence;
using LeRelais.Infrastructure.Seeding;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddCors(o => o.AddDefaultPolicy(p => p
    .WithOrigins("http://localhost:5177", "https://localhost:5177")
    .AllowAnyHeader()
    .AllowAnyMethod()));

// JWT auth
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        var jwt = builder.Configuration.GetSection("Jwt").Get<JwtOptions>()!;
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
            ClockSkew = TimeSpan.FromSeconds(30),
        };
    });



builder.Services.AddAuthorization();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();
app.UseCors();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// Apply migrations at startup (dev-only convenience; use a migration step in prod)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    // Retry migration: SQL Server container can take 30–90s to be ready.
    var attempts = 0;
    const int maxAttempts = 15;
    while (true)
    {
        try
        {
            await db.Database.MigrateAsync();
            break;
        }
        catch (Exception ex) when (attempts < maxAttempts)
        {
            attempts++;
            Console.WriteLine($"[startup] Migration attempt {attempts} failed: {ex.Message}. Retrying in 5s...");
            await Task.Delay(TimeSpan.FromSeconds(5));
        }
    }

    // Auto-seed demo data if configured.
    if (builder.Configuration.GetValue<bool>("Seed:AutoSeedOnStartup"))
    {
        var seeder = scope.ServiceProvider.GetRequiredService<IDemoSeedService>();
        var result = await seeder.SeedIfEmptyAsync();
        Console.WriteLine($"[startup] Seed: {result.Message}");
    }
}

app.Run();