using BookRest.Application.Common.Pagination;

namespace BookRest.Application.UnitTests.Pagination;

public class CursorPageBuilderTests
{
    private static string EncodeCursor(int item) => $"after-{item}";

    [Fact]
    public void CursorPageBuilder_WhenMoreRecordsThanPageSize_ShouldTrimAndPointCursorAtLastItem()
    {
        var page = CursorPageBuilder.Build(fetched: [1, 2, 3], pageSize: 2, encodeCursor: EncodeCursor);

        Assert.Equal([1, 2], page.Data);
        Assert.True(page.HasMore);
        // Ensure cursor doesn't point to 3 item (e.g. cursor is not "after-3")
        Assert.Equal("after-2", page.NextCursor);
    }

    [Theory]
    [InlineData(0)] // No records
    [InlineData(1)] // 1 records on the page
    [InlineData(2)] // One full page
    public void CursorPageBuilder_WhenRecordsFitInOnePage_ShouldIndicateNoMoreAndReturnNoCursor(int rowCount)
    {
        var fetched = Enumerable.Range(1, rowCount).ToList();

        var page = CursorPageBuilder.Build(fetched: fetched, pageSize: 2, encodeCursor: EncodeCursor);

        Assert.Equal(rowCount, page.Data.Count);
        Assert.False(page.HasMore);
        Assert.Null(page.NextCursor);
    }
}
