namespace SmartLiving.BLL.Integrations.Storage;

/// <summary>Private file storage (identity documents, meter photos, maintenance evidence).</summary>
public interface IFileStorage
{
    /// <returns>Storage path to save in the database (never a public URL).</returns>
    Task<string> StorePrivateAsync(Stream content, string fileName, string contentType, CancellationToken cancellationToken);

    /// <summary>Opens a file saved by <see cref="StorePrivateAsync"/>; null when it no longer exists.</summary>
    Task<Stream?> OpenReadAsync(string storagePath, CancellationToken cancellationToken);
}

/// <summary>Local-disk storage under <c>Storage:RootPath</c> (development). Production uses object storage (R2).</summary>
public sealed class LocalFileStorage(string rootPath) : IFileStorage
{
    public async Task<string> StorePrivateAsync(Stream content, string fileName, string contentType, CancellationToken cancellationToken)
    {
        var relative = Path.Combine("private", $"{Guid.NewGuid():N}{Path.GetExtension(fileName)}");
        var fullPath = Path.Combine(rootPath, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        await using var file = File.Create(fullPath);
        await content.CopyToAsync(file, cancellationToken);
        return relative.Replace('\\', '/');
    }

    public Task<Stream?> OpenReadAsync(string storagePath, CancellationToken cancellationToken)
    {
        // Only paths under the storage root can be read (no "../" escape).
        var root = Path.GetFullPath(rootPath);
        var fullPath = Path.GetFullPath(Path.Combine(root, storagePath));
        if (!fullPath.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal) || !File.Exists(fullPath))
        {
            return Task.FromResult<Stream?>(null);
        }
        return Task.FromResult<Stream?>(File.OpenRead(fullPath));
    }
}
