using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TSQR.Support.Domain;
using TSQR.Support.Infrastructure.Storage;
using TSQR.Support.WebApi.Storage;

namespace TSQR.Support.Tests;

public class AttachmentStorageRegistrationTests
{
    private static IConfiguration Config(string? root)
    {
        var values = new Dictionary<string, string?>();
        if (root is not null)
        {
            values["AttachmentStorage:RootPath"] = root;
        }

        return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    }

    [Fact]
    public async Task AddAttachmentStorage_WithRootPath_ResolvesFileSystemStorage()
    {
        var root = Path.Combine(Path.GetTempPath(), "tsqr-reg-" + Guid.NewGuid().ToString("N"));
        try
        {
            var services = new ServiceCollection();

            services.AddAttachmentStorage(Config(root));

            using var provider = services.BuildServiceProvider();
            var storage = provider.GetRequiredService<IAttachmentStorage>();
            Assert.IsType<FileSystemAttachmentStorage>(storage);

            var key = Guid.NewGuid().ToString("N");
            await storage.SaveAsync(key, new MemoryStream([1]));
            Assert.True(File.Exists(Path.Combine(root, key)));
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, true);
            }
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void AddAttachmentStorage_MissingRootPath_Throws(string? root)
    {
        var services = new ServiceCollection();

        Assert.Throws<InvalidOperationException>(() => services.AddAttachmentStorage(Config(root)));
    }
}
