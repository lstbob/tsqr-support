using TSQR.Support.Domain;
using TSQR.Support.Infrastructure.Storage;

namespace TSQR.Support.WebApi.Storage;

public static class AttachmentStorageRegistration
{
    public static IServiceCollection AddAttachmentStorage(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var rootPath = configuration["AttachmentStorage:RootPath"];
        if (string.IsNullOrWhiteSpace(rootPath))
            throw new InvalidOperationException("AttachmentStorage:RootPath is not configured.");

        services.AddSingleton<IAttachmentStorage>(new FileSystemAttachmentStorage(rootPath));
        return services;
    }
}
