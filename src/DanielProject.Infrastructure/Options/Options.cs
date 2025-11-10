namespace DanielProject.Infrastructure;

public sealed class JwtOptions
{
    public string? Key { get; set; }
    public string? Issuer { get; set; }
    public string? Audience { get; set; }
}

public sealed class StorageOptions
{
    public string? RootPath { get; set; }
}

public sealed class MockAuthOptions
{
    public List<DanielProject.Application.MockUser> Users { get; set; } = new();
}
