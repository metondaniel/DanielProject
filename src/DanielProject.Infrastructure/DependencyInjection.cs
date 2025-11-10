using DanielProject.Application;
using DanielProject.Infrastructure.Persistence;
using DanielProject.Infrastructure.Repositories;
using DanielProject.Infrastructure.Services;
using DanielProject.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DanielProject.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>(opt =>
    opt.UseSqlServer(
        configuration.GetConnectionString("DefaultConnection"),
        sql => sql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName)
                 .EnableRetryOnFailure(5, TimeSpan.FromSeconds(10), null)
    )
);

        services.Configure<JwtOptions>(configuration.GetSection("Jwt"));
        services.Configure<StorageOptions>(configuration.GetSection("Storage"));
        services.Configure<MockAuthOptions>(configuration.GetSection("MockAuth"));

        services.AddScoped<IDocumentRepository, DocumentRepository>();
        services.AddScoped<IFileStorage, LocalFileStorage>();
        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<IUsersProvider, UsersProvider>();
        services.AddScoped<IAuditService, AuditService>();

        return services;
    }
}
