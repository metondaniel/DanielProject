using DanielProject.Domain;
using System.Security.Claims;

namespace DanielProject.Application;

public interface IDocumentService
{
    Task<PagedResult<DocumentListItemDto>> SearchAsync(CurrentUser user, string? search, int page, int pageSize, string? contentType, string? tagsCsv);
    Task<DocumentDetailsDto?> GetAsync(CurrentUser user, Guid id);
    Task<DocumentDetailsDto> CreateAsync(CurrentUser user, string title, string? description, AccessType accessType, string contentType, string fileName, long fileSize, Stream file);
    Task<DocumentDetailsDto?> UpdateAsync(CurrentUser user, Guid id, string title, string? description, AccessType accessType, string? tagsCsv);
    Task<bool> DeleteAsync(CurrentUser user, Guid id);
    Task<(Stream stream, string contentType, string downloadName)?> OpenForDownloadAsync(CurrentUser user, Guid id);
    Task<bool> ShareAsync(CurrentUser user, Guid id, string? email, string? role, SharePermission permission);
    Task<bool> UnshareAsync(CurrentUser user, Guid id, Guid shareId);
}

internal sealed class DocumentService : IDocumentService
{
    private readonly IDocumentRepository _repo;
    private readonly IFileStorage _storage;
    private readonly IAuditService _audit;

    public DocumentService(IDocumentRepository repo, IFileStorage storage, IAuditService audit)
    {
        _repo = repo; _storage = storage; _audit = audit;
    }

    public async Task<PagedResult<DocumentListItemDto>> SearchAsync(CurrentUser user, string? search, int page, int pageSize, string? contentType, string? tagsCsv)
    {
        var list = await _repo.GetAccessibleAsync(user);

        if (!string.IsNullOrWhiteSpace(contentType))
        {
            var ct = contentType.Trim().ToLower();
            list = list.Where(d => d.ContentType.ToLower().Contains(ct)).ToList();
        }

        List<string>? tags = null;
        if (!string.IsNullOrWhiteSpace(tagsCsv))
        {
            tags = tagsCsv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                          .Select(t => t.ToLower()).ToList();
            if (tags.Count > 0)
            {
                list = list.Where(d => d.DocumentTags.Any(dt => tags.Contains(dt.Tag.Name.ToLower()))).ToList();
            }
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            string s = search.ToLower();
            list = list
                .Select(d =>
                {
                    int score = 0;
                    if ((d.Title ?? "").ToLower().Contains(s)) score += 30;
                    if ((d.Description ?? "").ToLower().Contains(s)) score += 10;
                    if (d.ContentType.ToLower().Contains(s)) score += 5;
                    if (d.DocumentTags.Any(dt => dt.Tag.Name.ToLower().Contains(s))) score += 20;
                    return (d, score);
                })
                .Where(x => x.score > 0)
                .OrderByDescending(x => x.score)
                .ThenByDescending(x => x.d.ModifiedAt)
                .Select(x => x.d)
                .ToList();
        }
        else
        {
            list = list.OrderByDescending(x => x.ModifiedAt).ToList();
        }

        var total = list.Count;
        var items = list.Skip((page - 1) * pageSize).Take(pageSize)
            .Select(d => new DocumentListItemDto
            {
                Id = d.Id,
                Title = d.Title,
                OwnerEmail = d.OwnerEmail,
                CreatedAt = d.CreatedAt,
                AccessType = d.AccessType,
                FileSizeBytes = d.FileSizeBytes
            }).ToList();

        return new PagedResult<DocumentListItemDto>
        {
            Page = page,
            PageSize = pageSize,
            Total = total,
            Items = items
        };
    }

    public async Task<DocumentDetailsDto?> GetAsync(CurrentUser user, Guid id)
    {
        var doc = await _repo.GetByIdAsync(id);
        if (doc is null || !CanView(doc, user)) return null;
        return MapDetails(doc);
    }

    public async Task<DocumentDetailsDto> CreateAsync(CurrentUser user, string title, string? description, AccessType accessType, string contentType, string fileName, long fileSize, Stream file)
    {
        var storagePath = await _storage.SaveAsync(fileName, file);
        var doc = new Document
        {
            Title = title,
            Description = description,
            OwnerId = user.Sub,
            OwnerEmail = user.Email,
            AccessType = accessType,
            FileName = fileName,
            StoragePath = storagePath,
            ContentType = contentType,
            FileSizeBytes = fileSize
        };
        await _repo.AddAsync(doc);
        await _repo.SaveChangesAsync();
        await _audit.LogAsync(user.Sub, user.Email, "DocumentCreated", nameof(Document), doc.Id.ToString(), null, null);
        return MapDetails(doc);
    }

    public async Task<DocumentDetailsDto?> UpdateAsync(CurrentUser user, Guid id, string title, string? description, AccessType accessType, string? tagsCsv)
    {
        var doc = await _repo.GetByIdAsync(id);
        if (doc is null) return null;
        if (!CanWrite(doc, user)) throw new UnauthorizedAccessException("No write permission");

        doc.Title = title;
        doc.Description = description;
        doc.AccessType = accessType;
        doc.ModifiedAt = DateTimeOffset.UtcNow;

        if (tagsCsv != null)
        {
            var incoming = tagsCsv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                                  .Select(t => t.ToLower()).Distinct().ToList();

            // Remove
            var toRemove = doc.DocumentTags.Where(dt => !incoming.Contains(dt.Tag.Name.ToLower())).ToList();
            foreach (var r in toRemove) doc.DocumentTags.Remove(r);

            // Add
            foreach (var name in incoming)
            {
                if (!doc.DocumentTags.Any(dt => dt.Tag.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
                {
                    doc.DocumentTags.Add(new DocumentTag { DocumentId = doc.Id, Tag = new Tag { Name = name } });
                }
            }
        }

        await _repo.UpdateAsync(doc);
        await _repo.SaveChangesAsync();
        await _audit.LogAsync(user.Sub, user.Email, "DocumentUpdated", nameof(Document), doc.Id.ToString(), null, null);
        return MapDetails(doc);
    }

    public async Task<bool> DeleteAsync(CurrentUser user, Guid id)
    {
        var doc = await _repo.GetByIdAsync(id);
        if (doc is null) return false;
        if (!CanWrite(doc, user)) throw new UnauthorizedAccessException("No write permission");

        await _repo.RemoveAsync(doc);
        await _repo.SaveChangesAsync();
        await _storage.DeleteAsync(doc.StoragePath);
        await _audit.LogAsync(user.Sub, user.Email, "DocumentDeleted", nameof(Document), doc.Id.ToString(), null, null);
        return true;
    }

    public async Task<(Stream stream, string contentType, string downloadName)?> OpenForDownloadAsync(CurrentUser user, Guid id)
    {
        var doc = await _repo.GetByIdAsync(id);
        if (doc is null || !CanView(doc, user)) return null;
        var stream = await _storage.OpenReadAsync(doc.StoragePath);
        await _audit.LogAsync(user.Sub, user.Email, "DocumentDownloaded", nameof(Document), doc.Id.ToString(), null, null);
        return (stream, doc.ContentType, doc.FileName);
    }

    public async Task<bool> ShareAsync(CurrentUser user, Guid id, string? email, string? roleTarget, SharePermission permission)
    {
        var doc = await _repo.GetByIdAsync(id);
        if (doc is null) return false;
        if (!(doc.OwnerId == user.Sub || user.Role == "Admin" || user.Role == "Manager"))
            throw new UnauthorizedAccessException("No permission to share");

        doc.Shares.Add(new DocumentShare
        {
            DocumentId = id,
            SharedWithEmail = email,
            SharedWithRole = roleTarget,
            Permission = permission
        });

        await _repo.SaveChangesAsync();
        await _audit.LogAsync(user.Sub, user.Email, "DocumentShared", nameof(Document), doc.Id.ToString(), null, $"email={email}, role={roleTarget}, perm={permission}");
        return true;
    }

    public async Task<bool> UnshareAsync(CurrentUser user, Guid id, Guid shareId)
    {
        var doc = await _repo.GetByIdAsync(id);
        if (doc is null) return false;
        if (!(doc.OwnerId == user.Sub || user.Role == "Admin" || user.Role == "Manager"))
            throw new UnauthorizedAccessException("No permission to unshare");

        var share = doc.Shares.FirstOrDefault(s => s.Id == shareId);
        if (share is null) return false;
        doc.Shares.Remove(share);

        await _repo.UpdateAsync(doc);
        await _repo.SaveChangesAsync();
        await _audit.LogAsync(user.Sub, user.Email, "DocumentUnshared", nameof(Document), doc.Id.ToString(), null, $"shareId={shareId}");
        return true;
    }

    private static bool CanView(Document doc, CurrentUser user) =>
        doc.AccessType switch
        {
            AccessType.Public => true,
            AccessType.Private => doc.OwnerId == user.Sub || user.Role == "Admin",
            AccessType.Restricted => doc.OwnerId == user.Sub || user.Role == "Admin" ||
                                     doc.Shares.Any(s => (s.SharedWithUserId == user.Sub) || (s.SharedWithRole != null && s.SharedWithRole == user.Role)),
            _ => false
        };

    private static bool CanWrite(Document doc, CurrentUser user) =>
        doc.OwnerId == user.Sub || user.Role == "Admin" ||
        doc.Shares.Any(s => s.Permission == SharePermission.Write &&
            ((s.SharedWithUserId == user.Sub) || (s.SharedWithRole != null && s.SharedWithRole == user.Role)));

    private static DocumentDetailsDto MapDetails(Document d) =>
        new DocumentDetailsDto
        {
            Id = d.Id,
            Title = d.Title,
            Description = d.Description,
            OwnerEmail = d.OwnerEmail,
            CreatedAt = d.CreatedAt,
            AccessType = d.AccessType,
            FileSizeBytes = d.FileSizeBytes,
            ContentType = d.ContentType,
            Tags = d.DocumentTags.Select(dt => dt.Tag.Name),
            Shares = d.Shares.Select(s => new { s.Id, s.SharedWithEmail, s.SharedWithRole, s.Permission, s.CreatedAt })
        };
}
