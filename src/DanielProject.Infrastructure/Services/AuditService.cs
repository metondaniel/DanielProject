using DanielProject.Application;
using DanielProject.Domain;
using DanielProject.Infrastructure.Persistence;

namespace DanielProject.Infrastructure.Services;

public sealed class AuditService : IAuditService
{
    private readonly AppDbContext _db;
    public AuditService(AppDbContext db) => _db = db;

    public async Task LogAsync(string? userId, string? email, string action, string? entityType, string? entityId, string? ip, string? details = null)
    {
        _db.AuditLogs.Add(new AuditLog
        {
            UserId = userId,
            UserEmail = email,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            IpAddress = ip,
            Details = details
        });
        await _db.SaveChangesAsync();
    }
}
