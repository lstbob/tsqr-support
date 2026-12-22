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
    public void AddAttachmentStorage_WithRootPath_ResolvesFileSystemStorage()
    {
        var root = Path.Combine(Path.GetTempPath(), "tsqr-reg-" + Guid.NewGuid().ToString("N"));
        var services = new ServiceCollection();

        services.AddAttachmentStorage(Config(root));

        using var provider = services.BuildServiceProvider();
        Assert.IsType<FileSystemAttachmentStorage>(provider.GetRequiredService<IAttachmentStorage>());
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
