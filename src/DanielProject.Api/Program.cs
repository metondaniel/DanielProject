using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using DanielProject.Application;
using DanielProject.Infrastructure;
using DanielProject.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Versioning;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.Threading.RateLimiting;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

var builder = WebApplication.CreateBuilder(args);
// 
// efine the controllers, documentation and Api version
builder.Services.AddControllers().AddJsonOptions(o => o.JsonSerializerOptions.PropertyNamingPolicy = null);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddApiVersioning(o =>
{
    o.DefaultApiVersion = new ApiVersion(1, 0);
    o.AssumeDefaultVersionWhenUnspecified = true;
    o.ReportApiVersions = true;
    o.ApiVersionReader = new UrlSegmentApiVersionReader();
});

// CORS
builder.Services.AddCors(options =>
{
    var allowed = new[]
    {
        "http://localhost:5173",
        "http://localhost:5174",
        "http://127.0.0.1:5173",
        "http://127.0.0.1:5174"
    };
    options.AddPolicy("default", policy => policy.WithOrigins(allowed).AllowAnyHeader().AllowAnyMethod().AllowCredentials().WithExposedHeaders("Content-Disposition"));
});

// Infrastructure + Application
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApplication();

// Auth (JWT)
var jwt = builder.Configuration.GetSection("Jwt").Get<DanielProject.Infrastructure.JwtOptions>() ?? new();
var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key ?? "SuperSecretDevelopmentKey_ChangeMe"));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt.Issuer ?? "DanielProject",
            ValidAudience = jwt.Audience ?? "DanielProject",
            IssuerSigningKey = key,
            ClockSkew = TimeSpan.FromSeconds(15)
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("Admin", p => p.RequireRole("Admin"));
    options.AddPolicy("Manager", p => p.RequireRole("Admin", "Manager"));
    options.AddPolicy("Contributor", p => p.RequireRole("Admin", "Manager", "Contributor"));
    options.AddPolicy("Viewer", p => p.RequireRole("Admin", "Manager", "Contributor", "Viewer"));
});

builder.Services.AddRateLimiter(options =>
{
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
    {
        var keyUser = httpContext.User?.FindFirstValue(JwtRegisteredClaimNames.Sub);
        var key = keyUser ?? httpContext.Connection.RemoteIpAddress?.ToString() ?? "anon";
        return RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            AutoReplenishment = true,
            PermitLimit = 100,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst
        });
    });
    options.RejectionStatusCode = 429;
});

builder.Services.AddTransient<ErrorHandlingMiddleware>();

var app = builder.Build();

// Security headers
app.UseWhen(ctx => ctx.Request.Path.StartsWithSegments("/swagger"), branch =>
{
    branch.Use(async (ctx, next) =>
    {
        ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
        ctx.Response.Headers["X-Frame-Options"] = "DENY";
        ctx.Response.Headers["Referrer-Policy"] = "no-referrer";
        ctx.Response.Headers["Content-Security-Policy"] =
            "default-src 'self'; " +
            "script-src 'self' 'unsafe-inline'; " +
            "style-src 'self' 'unsafe-inline'; " +
            "img-src 'self' data:; " +
            "object-src 'none'; " +
            "frame-ancestors 'none'";
        await next();
    });
});

app.Use(async (ctx, next) =>
{
    if (!ctx.Request.Path.StartsWithSegments("/swagger"))
    {
        ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
        ctx.Response.Headers["X-Frame-Options"] = "DENY";
        ctx.Response.Headers["Referrer-Policy"] = "no-referrer";
        ctx.Response.Headers["Content-Security-Policy"] =
            "default-src 'self'; " +
            "script-src 'self'; " +       
            "style-src 'self'; " +        
            "img-src 'self' data:; " +
            "object-src 'none'; " +
            "frame-ancestors 'none'";
    }
    await next();
});


app.UseMiddleware<ErrorHandlingMiddleware>();

app.UseSwagger();
app.UseSwaggerUI();

//if (!app.Environment.IsDevelopment())
//{
//    app.UseHttpsRedirection();
//}
app.UseCors("default");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
//Migration and seed to do the initial setup
using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    const int maxRetries = 10;
    var delay = TimeSpan.FromSeconds(2);

    for (int attempt = 1; attempt <= maxRetries; attempt++)
    {
        try
        {
            await db.Database.MigrateAsync();
            logger.LogInformation("EF Migrations applied successfully.");
            break;
        }
        catch (SqlException ex) when (ex.Number == 1801)
        {
            logger.LogWarning(ex, "Database already exists. Continuing startup.");
            break; 
        }
        catch (SqlException ex) when (
            
            ex.Number is 4060   
                     or 18456   
                     or 40613   
        )
        {
            if (attempt == maxRetries) throw;
            logger.LogWarning(ex, "SQL not ready (attempt {Attempt}/{Max}). Retrying in {Delay}s...", attempt, maxRetries, delay.TotalSeconds);
            await Task.Delay(delay);
            delay = TimeSpan.FromSeconds(Math.Min(delay.TotalSeconds * 1.5, 15));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unexpected error applying migrations.");
            throw;
        }
    }

    var storage = scope.ServiceProvider
        .GetRequiredService<IOptions<DanielProject.Infrastructure.StorageOptions>>().Value;
    var storageRoot = storage.RootPath ?? "/app/storage";
    Directory.CreateDirectory(storageRoot);
    await DanielProject.Infrastructure.DbSeeder.SeedAsync(db, logger, storageRoot);
}
app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
app.Run();

// ==================================
// Middleware to handle the security
// ==================================
public sealed class ErrorHandlingMiddleware : IMiddleware
{
    private readonly ILogger<ErrorHandlingMiddleware> _logger;
    public ErrorHandlingMiddleware(ILogger<ErrorHandlingMiddleware> logger) => _logger = logger;

    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            await next(context);
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogWarning(ex, "Unauthorized");
            ProblemDetails problem = new()
            {
                Title = "Unauthorized",
                Status = StatusCodes.Status401Unauthorized,
                Detail = ex.Message
            };
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(problem);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled error");
            ProblemDetails problem = new()
            {
                Title = "Internal Server Error",
                Status = StatusCodes.Status500InternalServerError,
                Detail = "An unexpected error occurred."
            };
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            await context.Response.WriteAsJsonAsync(problem);
        }
        finally
        {
            sw.Stop();
            _logger.LogInformation("HTTP {method} {path} => {status} in {elapsed} ms",
                context.Request.Method, context.Request.Path, context.Response.StatusCode, sw.ElapsedMilliseconds);
        }
    }
}
