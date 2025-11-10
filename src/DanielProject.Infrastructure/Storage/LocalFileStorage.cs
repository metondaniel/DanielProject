using DanielProject.Application;
using Microsoft.Extensions.Options;

namespace DanielProject.Infrastructure.Storage;

public sealed class LocalFileStorage : IFileStorage
{
    private readonly string _root;
    public LocalFileStorage(IOptions<StorageOptions> opts)
    {
        _root = opts.Value.RootPath ?? "/app/storage";
        Directory.CreateDirectory(_root);
    }

    public async Task<string> SaveAsync(string fileName, Stream stream)
    {
        var safeName = SanitizeFileName(fileName);
        var id = Guid.NewGuid().ToString("N");
        var folder = Path.Combine(_root, DateTime.UtcNow.ToString("yyyy/MM/dd"));
        Directory.CreateDirectory(folder);
        var fullPath = Path.Combine(folder, $"{id}-{safeName}");
        using (var fs = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 8192, useAsync: true))
        {
            await stream.CopyToAsync(fs);
        }
        return fullPath;
    }

    public Task<Stream> OpenReadAsync(string storagePath)
    {
        var fs = new FileStream(storagePath, FileMode.Open, FileAccess.Read, FileShare.Read, 8192, useAsync: true);
        return Task.FromResult<Stream>(fs);
    }

    public Task DeleteAsync(string storagePath)
    {
        if (File.Exists(storagePath)) File.Delete(storagePath);
        return Task.CompletedTask;
    }

    private static string SanitizeFileName(string fileName)
    {
        foreach (var c in Path.GetInvalidFileNameChars())
        {
            fileName = fileName.Replace(c, '_');
        }
        return fileName;
    }
}
