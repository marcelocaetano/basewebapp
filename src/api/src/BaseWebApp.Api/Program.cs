using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.EntityFrameworkCore;
using System.Text;
using BaseWebApp.Domain.Interfaces;
using BaseWebApp.Infrastructure.Context;
using BaseWebApp.Infrastructure.Data;
using BaseWebApp.Application.Interfaces;
using BaseWebApp.Infrastructure.Services;
using BaseWebApp.Api.Middleware;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// Register DB and Context
var connectionString = "Server=127.0.0.1;Port=3306;Database=basewebapp_db;User=root;Password=rootpassword;";
builder.Services.AddDbContext<BaseWebAppDbContext>(options =>
    options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString)));

builder.Services.AddScoped<ITenantContext, TenantContext>();
builder.Services.AddScoped<IJwtService, JwtService>();

// Register JWT Auth
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = "basewebapp",
            ValidAudience = "basewebapp",
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("SuperSecretKeyMustBe32BytesLong!!!"))
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("TenantMember", policy => policy.RequireClaim("role", "admin", "member"));
    options.AddPolicy("TenantAdmin", policy => policy.RequireClaim("role", "admin"));
    options.AddPolicy("PlatformAdmin", policy => policy.RequireClaim("isPlatformAdmin", "true"));
});

// Configure CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
        policy.SetIsOriginAllowed(origin =>
        {
            var host = new Uri(origin).Host;
            return host == "localhost" || host.EndsWith(".basewebapp.local");
        })
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials());
});

var app = builder.Build();

app.UseRouting();

// CORS must be before Authentication
app.UseCors("AllowFrontend");

app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<TenantMiddleware>();

app.MapControllers();
app.Run();
