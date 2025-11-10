using DanielProject.Application;
using DanielProject.Domain;
using DanielProject.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DanielProject.Infrastructure.Repositories;

internal sealed class DocumentRepository : IDocumentRepository
{
    private readonly AppDbContext _db;
    public DocumentRepository(AppDbContext db) => _db = db;

    public async Task<List<Document>> GetAccessibleAsync(CurrentUser user)
    {
        var q = _db.Documents
            .Include(d => d.DocumentTags).ThenInclude(dt => dt.Tag)
            .Include(d => d.Shares)
            .AsQueryable();

        q = q.Where(d => d.AccessType == AccessType.Public
                         || d.OwnerId == user.Sub
                         || d.Shares.Any(s => s.SharedWithUserId == user.Sub || (s.SharedWithRole != null && s.SharedWithRole == user.Role))
                         || user.Role == "Admin");

        return await q.ToListAsync();
    }

    public Task<Document?> GetByIdAsync(Guid id) =>
        _db.Documents
           .Include(d => d.DocumentTags).ThenInclude(dt => dt.Tag)
           .Include(d => d.Shares)
           .FirstOrDefaultAsync(d => d.Id == id);

    public async Task AddAsync(Document doc) => await _db.Documents.AddAsync(doc);

    public Task UpdateAsync(Document doc) => Task.CompletedTask;

    public Task RemoveAsync(Document doc) { _db.Documents.Remove(doc); return Task.CompletedTask; }

    public Task SaveChangesAsync() => _db.SaveChangesAsync();
}
