using TSQR.Support.Domain;

namespace TSQR.Support.Tests;

public class AttachmentContentTypeTests
{
    public static TheoryData<byte[], string> Signatures => new()
    {
        { [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A], "image/png" },
        { [0xFF, 0xD8, 0xFF, 0xE0, 0, 0, 0, 0], "image/jpeg" },
        { "GIF87a\0\0"u8.ToArray(), "image/gif" },
        { "GIF89a\0\0"u8.ToArray(), "image/gif" },
        { "%PDF-1.7"u8.ToArray(), "application/pdf" },
    };

    [Theory]
    [MemberData(nameof(Signatures))]
    public void Detect_KnownSignatures_ReturnsMimeType(byte[] bytes, string expected)
    {
        Assert.Equal(expected, AttachmentContentType.Detect(bytes));
    }

    [Theory]
    [InlineData(new byte[] { 0x4D, 0x5A, 0x90, 0, 3, 0, 0, 0 })]
    [InlineData(new byte[] { 0x3C, 0x68, 0x74, 0x6D, 0x6C, 0x3E, 0, 0 })]
    [InlineData(new byte[] { })]
    [InlineData(new byte[] { 0x89, 0x50, 0x4E, 0x47 })]
    public void Detect_UnknownOrTruncatedBytes_ReturnsNull(byte[] bytes)
    {
        Assert.Null(AttachmentContentType.Detect(bytes));
    }

    [Theory]
    [InlineData("a.png", "image/png", true)]
    [InlineData("A.PNG", "image/png", true)]
    [InlineData("a.jpg", "image/jpeg", true)]
    [InlineData("a.jpeg", "image/jpeg", true)]
    [InlineData("a.JPG", "image/jpeg", true)]
    [InlineData("a.gif", "image/gif", true)]
    [InlineData("a.PDF", "application/pdf", true)]
    [InlineData("a.exe", "image/png", false)]
    [InlineData("a.png", "application/pdf", false)]
    [InlineData("a", "image/png", false)]
    public void ExtensionMatches_IsCaseInsensitive_AndMapsJpgAndJpegToJpeg(string name, string type, bool expected)
    {
        Assert.Equal(expected, AttachmentContentType.ExtensionMatches(name, type));
    }
}
