using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.EntityFrameworkCore;
using Esraa.Api.Data;
using Esraa.Api.Middlewares;
using Esraa.Api.Services;
using Scalar.AspNetCore;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// ==========================================
// 1. Dependency Injection Container (Services)
// ==========================================
builder.Services.AddControllers();
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer<BearerSecuritySchemeTransformer>();
    options.AddOperationTransformer<AuthorizeOperationTransformer>();
});

// Centralized exception handling: unhandled exceptions become RFC 7807 ProblemDetails responses
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

// Register the service layer in the DI container (Scoped = one instance per HTTP request)
builder.Services.AddScoped<IPostService, PostService>();
builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();

// Register the database context (SQLite). The connection string comes from appsettings.json
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(connectionString).AddInterceptors(new NotificationInterceptor()));


// Authentication: validate the JWT sent in the Authorization header
var jwtSettings = builder.Configuration.GetSection("JwtSettings");
var secretKey = jwtSettings["Key"]
    ?? throw new InvalidOperationException("JwtSettings:Key is missing from the configuration.");

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
        ValidateIssuer = true,
        ValidIssuer = jwtSettings["Issuer"],
        ValidateAudience = true,
        ValidAudience = jwtSettings["Audience"],
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero // no extra grace period after the token expires
    };
});

// Authorization: enables [Authorize] / [AllowAnonymous]
builder.Services.AddAuthorization();

// Rate limiting per client IP: "auth" for register / login / change-password, "write" for creating posts and comments
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("auth", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
    o.AddPolicy("write", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1) }));
});

// CORS policy: lets the React/Vite app (port 5173) call this API from the browser
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowViteApp", policy =>
    {
        policy.WithOrigins("http://localhost:5173")
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// Demo data for the final presentation: migrate + seed, Development only (never seed known passwords in production)
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var seedDb = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await DatabaseSeeder.SeedAsync(seedDb);
    await AdminBootstrap.EnsureAsync(seedDb, app.Configuration);
}

// ==========================================
// 2. Middleware Request Pipeline
// ==========================================
// First in the pipeline so it catches exceptions thrown by everything after it (uses GlobalExceptionHandler)
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    // Generates the OpenAPI JSON document at /openapi/v1.json
    app.MapOpenApi();

    // Scalar is only a UI: it reads the document produced by MapOpenApi()
    app.MapScalarApiReference(options =>
    {
        options.WithTitle("Esraa API Reference")
               .WithTheme(ScalarTheme.Moon)
               .WithDefaultHttpClient(ScalarTarget.CSharp, ScalarClient.HttpClient);
    });
}

app.UseHttpsRedirection();

// Order matters: UseCors goes after UseHttpsRedirection and before UseAuthorization / MapControllers
app.UseCors("AllowViteApp");
app.UseRateLimiter();

// Order matters: first identify the user (Authentication), then check permissions (Authorization)
app.UseAuthentication();
app.UseAuthorization();

// Quick health check using a Minimal API endpoint (kept for later sessions)
app.MapGet("/api/ping", () => Results.Ok(new
{
    Message = "Esraa API is running successfully!",
    Session = 30,
    Timestamp = DateTime.UtcNow
})).WithName("GetPingStatus");

app.MapControllers();

app.Run();
