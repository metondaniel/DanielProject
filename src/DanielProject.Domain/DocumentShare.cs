namespace DanielProject.Domain;

public sealed class DocumentShare
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid DocumentId { get; set; }
    public Document Document { get; set; } = default!;
    public string? SharedWithUserId { get; set; }
    public string? SharedWithEmail { get; set; }
    public string? SharedWithRole { get; set; } // Admin/Manager/Contributor/Viewer
    public SharePermission Permission { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
