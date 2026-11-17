using TSQR.Support.Domain;

namespace TSQR.Support.Tests;

public sealed class PaginationTests
{
    [Theory]
    [InlineData(1, 50, 1, 50)]
    [InlineData(3, 25, 3, 25)]
    [InlineData(0, 0, 1, 50)]
    [InlineData(-2, -10, 1, 50)]
    [InlineData(1, 500, 1, 200)]
    public void Normalize_ClampsPageAndPageSize(int page, int pageSize, int expectedPage, int expectedPageSize)
    {
        var (normalizedPage, normalizedPageSize) = Pagination.Normalize(page, pageSize);

        Assert.Equal(expectedPage, normalizedPage);
        Assert.Equal(expectedPageSize, normalizedPageSize);
    }

    [Theory]
    [InlineData(1, 50, 0)]
    [InlineData(2, 50, 50)]
    [InlineData(3, 25, 50)]
    [InlineData(0, 50, 0)]
    [InlineData(2, 0, 50)]
    public void Offset_UsesNormalizedPaging(int page, int pageSize, int expectedOffset)
    {
        Assert.Equal(expectedOffset, Pagination.Offset(page, pageSize));
    }
}
