namespace DanielProject.Domain;

public sealed class Tag
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = default!;
    public List<DocumentTag> DocumentTags { get; set; } = new();
}
