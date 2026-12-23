namespace TSQR.Support.Domain;

public static class AttachmentContentType
{
    public const string Png = "image/png";
    public const string Jpeg = "image/jpeg";
    public const string Gif = "image/gif";
    public const string Pdf = "application/pdf";
    public const int SignatureLength = 8;

    public static IReadOnlyCollection<string> Allowed { get; } = [Png, Jpeg, Gif, Pdf];

    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] JpegSignature = [0xFF, 0xD8, 0xFF];
    private static readonly byte[] Gif87 = "GIF87a"u8.ToArray();
    private static readonly byte[] Gif89 = "GIF89a"u8.ToArray();
    private static readonly byte[] PdfSignature = "%PDF-"u8.ToArray();

    public static string? Detect(ReadOnlySpan<byte> leadingBytes)
    {
        if (leadingBytes.StartsWith(PngSignature)) return Png;
        if (leadingBytes.StartsWith(JpegSignature)) return Jpeg;
        if (leadingBytes.StartsWith(Gif87) || leadingBytes.StartsWith(Gif89)) return Gif;
        if (leadingBytes.StartsWith(PdfSignature)) return Pdf;
        return null;
    }

    public static bool ExtensionMatches(string fileName, string contentType)
    {
        var extension = Path.GetExtension(fileName);
        return contentType switch
        {
            Png => extension.Equals(".png", StringComparison.OrdinalIgnoreCase),
            Jpeg => extension.Equals(".jpg", StringComparison.OrdinalIgnoreCase)
                || extension.Equals(".jpeg", StringComparison.OrdinalIgnoreCase),
            Gif => extension.Equals(".gif", StringComparison.OrdinalIgnoreCase),
            Pdf => extension.Equals(".pdf", StringComparison.OrdinalIgnoreCase),
            _ => false
        };
    }
}
