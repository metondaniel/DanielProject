using System;

namespace DanielProject.Domain;

public sealed class Document
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = default!;
    public string? Description { get; set; }
    public string OwnerId { get; set; } = default!;
    public string OwnerEmail { get; set; } = default!;
    public AccessType AccessType { get; set; }
    public string FileName { get; set; } = default!;
    public string StoragePath { get; set; } = default!;
    public string ContentType { get; set; } = default!;
    public long FileSizeBytes { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset ModifiedAt { get; set; } = DateTimeOffset.UtcNow;

    public List<DocumentTag> DocumentTags { get; set; } = new();
    public List<DocumentShare> Shares { get; set; } = new();
}
