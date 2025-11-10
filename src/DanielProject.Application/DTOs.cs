using DanielProject.Domain;

namespace DanielProject.Application;

public sealed class LoginRequest
{
    public string Email { get; set; } = default!;
    public string Password { get; set; } = default!;
}

public sealed class LoginResponse
{
    public string Token { get; set; } = default!;
    public object User { get; set; } = default!;
}

public sealed class DocumentCreateDto
{
    public string Title { get; set; } = default!;
    public string? Description { get; set; }
    public string AccessType { get; set; } = "Public";
    public string? Tags { get; set; }
}

public sealed class DocumentUpdateDto
{
    public string Title { get; set; } = default!;
    public string? Description { get; set; }
    public string AccessType { get; set; } = "Public";
    public string? Tags { get; set; }
}

public sealed class ShareRequestDto
{
    public string? Email { get; set; }
    public string? Role { get; set; }
    public string Permission { get; set; } = "Read";
}

public sealed class PagedResult<T>
{
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int Total { get; set; }
    public IEnumerable<T> Items { get; set; } = Enumerable.Empty<T>();
}

public class DocumentListItemDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = default!;
    public string OwnerEmail { get; set; } = default!;
    public DateTimeOffset CreatedAt { get; set; }
    public AccessType AccessType { get; set; }
    public long FileSizeBytes { get; set; }
}

public class DocumentDetailsDto : DocumentListItemDto
{
    public string? Description { get; set; }
    public string ContentType { get; set; } = default!;
    public IEnumerable<string> Tags { get; set; } = Enumerable.Empty<string>();
    public IEnumerable<object> Shares { get; set; } = Enumerable.Empty<object>();
}
