namespace TSQR.Support.Domain;

public sealed class Attachment : Entity<AttachmentId>
{
    public const long MaxSizeBytes = 10 * 1024 * 1024;
    public const int MaxFileNameLength = 255;

    public string FileName { get; }
    public string ContentType { get; }
    public long SizeBytes { get; }
    public string StorageKey { get; }
    public DateTime UploadedAt { get; }

    private Attachment(
        AttachmentId id,
        string fileName,
        string contentType,
        long sizeBytes,
        string storageKey,
        DateTime uploadedAt) : base(id)
    {
        FileName = fileName;
        ContentType = contentType;
        SizeBytes = sizeBytes;
        StorageKey = storageKey;
        UploadedAt = uploadedAt;
    }

    internal static Result<Attachment> Create(
        string fileName,
        string contentType,
        long sizeBytes,
        ReadOnlySpan<byte> leadingBytes,
        DateTime uploadedAt)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return new ValidationError("FileName", "File name is required.");
        fileName = fileName.Trim();
        if (fileName.Length > MaxFileNameLength)
            return new ValidationError("FileName", $"File name cannot exceed {MaxFileNameLength} characters.");
        if (fileName is "." or ".." || fileName.Any(c => c is '/' or '\\' || char.IsControl(c)))
            return new ValidationError("FileName", "File name contains invalid characters.");

        if (sizeBytes <= 0 || sizeBytes > MaxSizeBytes)
            return new ValidationError("Size", $"File size must be between 1 and {MaxSizeBytes} bytes.");

        var type = contentType?.Trim().ToLowerInvariant();
        if (type is null || !AttachmentContentType.Allowed.Contains(type))
            return new ValidationError("ContentType", "File type is not allowed.");
        if (!AttachmentContentType.ExtensionMatches(fileName, type))
            return new ValidationError("ContentType", "File extension does not match the file type.");

        if (AttachmentContentType.Detect(leadingBytes) != type)
            return new ValidationError("Content", "File content does not match the declared type.");

        if (uploadedAt == default)
            return new ValidationError("UploadedAt", "Upload date is required.");

        return new Attachment(
            new AttachmentId(0),
            fileName,
            type,
            sizeBytes,
            Guid.NewGuid().ToString("N"),
            uploadedAt);
    }
}
