namespace OnlineSrs.Api.Infrastructure.Files;

public interface IFileStorage
{
    /// <summary>Saves the stream and returns the relative path to keep in StoredFilePath.</summary>
    Task<string> SaveAsync(int applicationId, string extension, Stream content, CancellationToken ct);

    Stream OpenRead(string storedPath);

    void Delete(string storedPath);
}

/// <summary>
/// Files on the local disk under <c>Storage:UploadsPath</c> (default "uploads" next to the application, outside any public folder).
/// The path is built from the application id, a random GUID and the checked extension. The name sent by the client is never used.
/// </summary>
public sealed class LocalFileStorage : IFileStorage
{
    private readonly string _root;

    public LocalFileStorage(IConfiguration configuration, IHostEnvironment environment)
    {
        var configured = configuration["Storage:UploadsPath"];
        var path = string.IsNullOrWhiteSpace(configured) ? "uploads" : configured;
        _root = Path.GetFullPath(Path.IsPathRooted(path) ? path : Path.Combine(environment.ContentRootPath, path));
    }

    public async Task<string> SaveAsync(int applicationId, string extension, Stream content, CancellationToken ct)
    {
        var relative = $"{applicationId}/{Guid.NewGuid():N}.{extension}";
        var full = Resolve(relative);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);

        await using var target = new FileStream(full, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await content.CopyToAsync(target, ct);
        return relative;
    }

    public Stream OpenRead(string storedPath) => new FileStream(Resolve(storedPath), FileMode.Open, FileAccess.Read, FileShare.Read);

    public void Delete(string storedPath)
    {
        var full = Resolve(storedPath);
        if (File.Exists(full))
        {
            File.Delete(full);
        }
    }

    /// <summary>Maps a stored path to a file inside the uploads folder. Anything that would leave it is refused.</summary>
    private string Resolve(string relative)
    {
        var full = Path.GetFullPath(Path.Combine(_root, relative));
        if (!full.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The stored path is outside the uploads folder.");
        }

        return full;
    }
}
