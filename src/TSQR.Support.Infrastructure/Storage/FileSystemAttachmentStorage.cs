using System.Text.RegularExpressions;

namespace TSQR.Support.Infrastructure.Storage;

public sealed partial class FileSystemAttachmentStorage : IAttachmentStorage
{
    private readonly string _root;

    public FileSystemAttachmentStorage(string rootPath)
    {
        if (string.IsNullOrWhiteSpace(rootPath))
            throw new ArgumentException("Root path is required.", nameof(rootPath));
        _root = Path.GetFullPath(rootPath);
    }

    public async Task SaveAsync(string storageKey, Stream content, CancellationToken cancellationToken = default)
    {
        var path = PathFor(storageKey);
        Directory.CreateDirectory(_root);
        if (File.Exists(path))
            throw new IOException("An attachment already exists for this storage key.");

        var temp = path + ".tmp";
        var target = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        try
        {
            await using (target)
            {
                var buffer = new byte[81920];
                long total = 0;
                int read;
                while ((read = await content.ReadAsync(buffer, cancellationToken)) > 0)
                {
                    total += read;
                    if (total > Attachment.MaxSizeBytes)
                        throw new InvalidOperationException(
                            $"Attachment content cannot exceed {Attachment.MaxSizeBytes} bytes.");
                    await target.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                }
            }

            File.Move(temp, path, overwrite: false);
        }
        catch
        {
            File.Delete(temp);
            throw;
        }
    }

    public Task<Stream?> OpenReadAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        var path = PathFor(storageKey);
        if (!File.Exists(path))
            return Task.FromResult<Stream?>(null);

        Stream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        return Task.FromResult<Stream?>(stream);
    }

    public Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        File.Delete(PathFor(storageKey));
        return Task.CompletedTask;
    }

    private string PathFor(string storageKey)
    {
        if (storageKey is null || !KeyPattern().IsMatch(storageKey))
            throw new ArgumentException("Storage key must be 32 lowercase hexadecimal characters.", nameof(storageKey));
        return Path.Combine(_root, storageKey);
    }

    [GeneratedRegex("^[0-9a-f]{32}\\z")]
    private static partial Regex KeyPattern();
}
