using DanielProject.Domain;

namespace DanielProject.Application;

public record CurrentUser(string Sub, string Email, string Role);

public interface IFileStorage
{
    Task<string> SaveAsync(string fileName, Stream stream);
    Task<Stream> OpenReadAsync(string storagePath);
    Task DeleteAsync(string storagePath);
}

public interface ITokenService
{
    string CreateToken(MockUser user);
}

public interface IUsersProvider
{
    IReadOnlyList<MockUser> GetUsers();
}

public sealed class MockUser
{
    public string Sub { get; set; } = default!;
    public string Email { get; set; } = default!;
    public string Password { get; set; } = default!;
    public string Role { get; set; } = default!;
}

public interface IAuditService
{
    Task LogAsync(string? userId, string? email, string action, string? entityType, string? entityId, string? ip, string? details = null);
}

public interface IDocumentRepository
{
    Task<List<Document>> GetAccessibleAsync(CurrentUser user);
    Task<Document?> GetByIdAsync(Guid id);
    Task AddAsync(Document doc);
    Task UpdateAsync(Document doc);
    Task RemoveAsync(Document doc);
    Task SaveChangesAsync();
}
