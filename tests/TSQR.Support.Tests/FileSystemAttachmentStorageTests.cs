using TSQR.Support.Infrastructure.Storage;

namespace TSQR.Support.Tests;

public class FileSystemAttachmentStorageTests : IDisposable
{
    private const long MaxSize = 10485760;
    private readonly string _parent = Path.Combine(Path.GetTempPath(), "tsqr-att-" + Guid.NewGuid().ToString("N"));
    private readonly string _root;

    public FileSystemAttachmentStorageTests()
    {
        _root = Path.Combine(_parent, "root");
        Directory.CreateDirectory(_root);
    }

    public void Dispose()
    {
        if (Directory.Exists(_parent))
        {
            Directory.Delete(_parent, true);
        }
    }

    private static string NewKey() => Guid.NewGuid().ToString("N");

    private static async Task<byte[]> ReadAll(Stream? stream)
    {
        Assert.NotNull(stream);
        await using (stream)
        {
            using var ms = new MemoryStream();
            await stream.CopyToAsync(ms);
            return ms.ToArray();
        }
    }

    [Fact]
    public async Task Save_ThenOpenRead_ReturnsSameBytes()
    {
        var storage = new FileSystemAttachmentStorage(_root);
        var key = NewKey();
        var bytes = new byte[2048];
        new Random(1).NextBytes(bytes);

        await storage.SaveAsync(key, new MemoryStream(bytes));

        Assert.Equal(bytes, await ReadAll(await storage.OpenReadAsync(key)));
        Assert.True(File.Exists(Path.Combine(_root, key)));
    }

    [Fact]
    public async Task OpenRead_MissingKey_ReturnsNull()
    {
        var storage = new FileSystemAttachmentStorage(_root);

        Assert.Null(await storage.OpenReadAsync(NewKey()));
    }

    [Fact]
    public async Task Delete_RemovesFile_AndMissingKeyDoesNotThrow()
    {
        var storage = new FileSystemAttachmentStorage(_root);
        var key = NewKey();
        await storage.SaveAsync(key, new MemoryStream([1, 2, 3]));

        await storage.DeleteAsync(key);
        await storage.DeleteAsync(key);

        Assert.Null(await storage.OpenReadAsync(key));
        Assert.Empty(Directory.GetFiles(_root));
    }

    [Theory]
    [InlineData("../../etc/passwd")]
    [InlineData("ABC")]
    [InlineData("0123456789ABCDEF0123456789ABCDEF")]
    [InlineData("0123456789abcdef0123456789abcdef\n")]
    public async Task MalformedKey_ThrowsArgumentException_AndWritesNothing(string key)
    {
        var storage = new FileSystemAttachmentStorage(_root);

        await Assert.ThrowsAsync<ArgumentException>(() => storage.SaveAsync(key, new MemoryStream([1, 2, 3])));
        await Assert.ThrowsAsync<ArgumentException>(() => storage.OpenReadAsync(key));
        await Assert.ThrowsAsync<ArgumentException>(() => storage.DeleteAsync(key));

        Assert.Empty(Directory.GetFiles(_root, "*", SearchOption.AllDirectories));
        Assert.Empty(Directory.GetFiles(_parent, "*", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task Save_ExistingKey_ThrowsIOException_AndKeepsOriginal()
    {
        var storage = new FileSystemAttachmentStorage(_root);
        var key = NewKey();
        await storage.SaveAsync(key, new MemoryStream("first"u8.ToArray()));

        await Assert.ThrowsAsync<IOException>(() => storage.SaveAsync(key, new MemoryStream("second"u8.ToArray())));

        Assert.Equal("first"u8.ToArray(), await ReadAll(await storage.OpenReadAsync(key)));
        Assert.Single(Directory.GetFiles(_root));
    }

    [Fact]
    public async Task Save_WhileAnotherSaveOfTheKeyIsInProgress_ThrowsIOException_AndKeepsItsTempFile()
    {
        var storage = new FileSystemAttachmentStorage(_root);
        var key = NewKey();
        var temp = Path.Combine(_root, key + ".tmp");
        await File.WriteAllBytesAsync(temp, [1, 2, 3]);

        await Assert.ThrowsAsync<IOException>(() => storage.SaveAsync(key, new MemoryStream([4, 5, 6])));

        Assert.Equal([1, 2, 3], await File.ReadAllBytesAsync(temp));
    }

    [Fact]
    public async Task Save_OversizeContent_ThrowsInvalidOperation_AndLeavesNoFile()
    {
        var storage = new FileSystemAttachmentStorage(_root);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => storage.SaveAsync(NewKey(), new MemoryStream(new byte[MaxSize + 1])));

        Assert.Empty(Directory.GetFiles(_root, "*", SearchOption.AllDirectories));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_BlankRoot_ThrowsArgumentException(string? root)
    {
        Assert.ThrowsAny<ArgumentException>(() => new FileSystemAttachmentStorage(root!));
    }
}
