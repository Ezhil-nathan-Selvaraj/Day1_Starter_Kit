using Microsoft.EntityFrameworkCore;
using PatientOnLine.Api.Data;
using PatientOnLine.Api.Services;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Day 9: App Insights - only if connection string is set (local runs without it)
var aiConn = builder.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"];
if (!string.IsNullOrWhiteSpace(aiConn))
{
    builder.Services.AddApplicationInsightsTelemetry(options =>
    {
        options.ConnectionString = aiConn;
        options.EnableAdaptiveSampling = true;
    });
}

// Add services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();

// Day 4 - EF Core + SQL Server
builder.Services.AddDbContext<PatientOnLineDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddScoped<TriageService>();

// Day 8: Rate limiting - 10 req/min per IP on triage
builder.Services.AddRateLimiter(options =>
{
    options.AddFixedWindowLimiter("triage", opt =>
    {
        opt.PermitLimit = 10;
        opt.Window = TimeSpan.FromMinutes(1);
        opt.QueueProcessingOrder = System.Threading.RateLimiting.QueueProcessingOrder.OldestFirst;
        opt.QueueLimit = 0;
    });
    options.RejectionStatusCode = 429;
});

var jwtKey = builder.Configuration["Jwt:Key"]!;
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.TokenValidationParameters = new TokenValidationParameters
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

// Configure pipeline
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

//// Day 8: API Key auth for triage only - /health stays public
//app.Use(async (context, next) =>
//{
//    if (context.Request.Path.StartsWithSegments("/api/support/triage"))
//    {
//        var expected = builder.Configuration["ApiKey"] ?? "dev-key-day8";
//        if (!context.Request.Headers.TryGetValue("X-Api-Key", out var key) || key != expected)
//        {
//            context.Response.StatusCode = 401;
//            await context.Response.WriteAsJsonAsync(new { error = "Unauthorized - missing or invalid X-Api-Key" });
//            return;
//        }
//    }
//    await next();
//});

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/health", () => new { status = "Healthy", timestamp = DateTime.UtcNow, version = "v1.8-Day11", environment = app.Environment.EnvironmentName });

// Auto-migrate on startup - so Docker + fresh SQL just works
// Retry: SQL container may still be starting when API starts
for (int attempt = 1; attempt <= 10; attempt++)
{
    try
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PatientOnLineDbContext>();
        db.Database.Migrate();
        Console.WriteLine("Database migrated successfully.");
        break;
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Migration attempt {attempt}/10 failed: {ex.Message}");
        if (attempt == 10) throw;
        Thread.Sleep(2000);
    }
}


// Keep WeatherForecast for reference
var summaries = new[] { "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching" };
app.MapGet("/weatherforecast", () =>
{
    var forecast = Enumerable.Range(1, 5).Select(index =>
        new WeatherForecast
        (
            DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
            Random.Shared.Next(-20, 55),
            summaries[Random.Shared.Next(summaries.Length)]
        ))
        .ToArray();
    return forecast;
})
.WithName("GetWeatherForecast");

app.Run();

record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}

