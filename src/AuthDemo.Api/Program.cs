using System.Text;
using AuthDemo.Application.DTOs;
using AuthDemo.Infrastructure;
using AuthDemo.Infrastructure.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// ============ CONFIGURATION ============

// Bind settings từ appsettings.json
builder.Services.Configure<JwtSettings>(
    builder.Configuration.GetSection(JwtSettings.SectionName));
builder.Services.Configure<GoogleSettings>(
    builder.Configuration.GetSection(GoogleSettings.SectionName));

// ============ SERVICES ============

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// Swagger với JWT support
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Auth Demo API",
        Version = "v1",
        Description = "OAuth2 Authentication Demo với JWT và Google Login"
    });

    // Thêm Authorization header vào Swagger
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Nhập JWT token. Ví dụ: eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9..."
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// Infrastructure services (DbContext, AuthService, TokenService...)
builder.Services.AddInfrastructure(builder.Configuration);

// ============ AUTHENTICATION ============

var jwtSettings = builder.Configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>()!;

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        // Validate issuer
        ValidateIssuer = true,
        ValidIssuer = jwtSettings.Issuer,

        // Validate audience
        ValidateAudience = true,
        ValidAudience = jwtSettings.Audience,

        // Validate lifetime
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero, // Không cho phép chênh lệch thời gian

        // Validate signature
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(jwtSettings.SecretKey))
    };

    // Events để debug
    options.Events = new JwtBearerEvents
    {
        OnAuthenticationFailed = context =>
        {
            if (context.Exception is SecurityTokenExpiredException)
            {
                context.Response.Headers.Append("Token-Expired", "true");
            }
            return Task.CompletedTask;
        }
    };
});

builder.Services.AddAuthorization();

// ============ CORS ============

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy
            .WithOrigins(
                "http://localhost:3000",   // React dev
                "http://localhost:5173",   // Vite dev
                "http://localhost:4200"    // Angular dev
            )
            .AllowCredentials()  // QUAN TRỌNG: Cho phép gửi cookies
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

// ============ BUILD APP ============

var app = builder.Build();

// ============ MIDDLEWARE ============

// Development: Swagger
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Auth Demo API v1");
        options.RoutePrefix = string.Empty; // Swagger ở root URL
    });
}

// HTTPS
app.UseHttpsRedirection();

// CORS (phải trước Authentication)
app.UseCors("AllowFrontend");

// Authentication & Authorization
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// ============ DATABASE MIGRATION ============

// Auto migrate database khi start (chỉ dùng cho development)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

// ============ RUN ============

app.Run();
