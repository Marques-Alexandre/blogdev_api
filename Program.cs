using BlogApi.Data;
using BlogApi.Models;
using BlogApi.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<TokenService>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opt =>
    {
        opt.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey =
                new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!)
                )
        };
    });

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend",
        policy =>
        {
            policy
                .AllowAnyOrigin()
                .AllowAnyHeader()
                .AllowAnyMethod();
        });
});

builder.Services.AddAuthorization();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    var retries = 10;
    var delayMs = 2000;

    for (var attempt = 1; attempt <= retries; attempt++)
    {
        try
        {
            // Cria as tabelas
            db.Database.Migrate();

            // Caso não exista usuário ADMIN, cria um padrão
            var adminEmail = builder.Configuration["SeedAdmin:Email"] ?? "admin@blogdev.com";
            var adminPassword = builder.Configuration["SeedAdmin:Password"] ?? "Admin@123";

            var hasAdmin = await db.Users.AnyAsync(u => u.Role == "ADMIN");
            if (!hasAdmin)
            {
                db.Users.Add(new User
                {
                    Name = "Administrador",
                    Email = adminEmail,
                    Role = "ADMIN",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(adminPassword)
                });

                await db.SaveChangesAsync();
            }

            break; 
        }
        catch (Exception ex) when (attempt < retries)
        {
            Console.WriteLine($"[DB] tentativa {attempt}/{retries} falhou. Aguardando {delayMs}ms... Erro: {ex.Message}");
            await Task.Delay(delayMs);
        }
    }
}

app.UseSwagger();
app.UseSwaggerUI();
app.UseCors("AllowFrontend");
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.Run();
